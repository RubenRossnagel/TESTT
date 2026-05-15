using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WebAPI.Infrastructure;
using WebAPI.Models.DrrApi;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services;

/// <summary>Ejecuta llamadas HTTP a DRR con Bearer, Idempotency-Key y registro de actividad.</summary>
public sealed class DrrApiClient : IDrrApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IDrrBearerTokenProvider _bearerProvider;
    private readonly IActivityLog _activityLog;
    private readonly ILogger<DrrApiClient> _logger;

    public DrrApiClient(
        IHttpClientFactory httpClientFactory,
        IDrrBearerTokenProvider bearerProvider,
        IActivityLog activityLog,
        ILogger<DrrApiClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _bearerProvider = bearerProvider;
        _activityLog = activityLog;
        _logger = logger;
    }

    public Task<DrrApiOperationResult> SendAsync(DrrApiCall call, CancellationToken cancellationToken = default)
        => SendInternalAsync(call, null, cancellationToken);

    public Task<DrrApiOperationResult> SendAsync(DrrApiCall call, string? manualBearer, CancellationToken cancellationToken = default)
        => SendInternalAsync(call, manualBearer, cancellationToken);

    public async Task<ApiResult<T>> SendAndDeserializeAsync<T>(DrrApiCall call, CancellationToken cancellationToken = default)
    {
        var raw = await SendInternalAsync(call, null, cancellationToken).ConfigureAwait(false);
        if (!raw.Ok || string.IsNullOrWhiteSpace(raw.FullResponseBody))
            return ApiResult<T>.Fail(raw.UserMessage ?? "Sin respuesta útil.", raw);

        try
        {
            var data = JsonSerializer.Deserialize<T>(raw.FullResponseBody, JsonOptions);
            if (data is null)
                return ApiResult<T>.Fail("No se pudo deserializar la respuesta.", raw);
            return ApiResult<T>.Ok(data, raw);
        }
        catch (JsonException ex)
        {
            await _activityLog.LogErrorAsync(call.LogCategory ?? "Api.Deserialize", ex, "JSON inválido", cancellationToken)
                .ConfigureAwait(false);
            return ApiResult<T>.Fail($"Error al interpretar JSON: {ex.Message}", raw);
        }
    }

    private async Task<DrrApiOperationResult> SendInternalAsync(
        DrrApiCall call,
        string? manualBearer,
        CancellationToken cancellationToken)
    {
        var category = call.LogCategory ?? $"Api.{call.Method.Method}.{call.RelativePath}";

        var path = call.RelativePath.TrimStart('/');
        var query = QueryStringBuilder.FromDictionary(call.QueryParameters);
        if (!string.IsNullOrEmpty(query))
            path += "?" + query;

        await _activityLog.LogInfoAsync(category, $"Inicio {call.Method.Method} {path}", null, cancellationToken)
            .ConfigureAwait(false);

        using var request = new HttpRequestMessage(call.Method, path);

        if (call.AuthMode != DrrApiAuthMode.None)
        {
            string? bearer;
            if (!string.IsNullOrWhiteSpace(manualBearer))
                bearer = manualBearer.Trim();
            else
            {
                var tokenResult = await _bearerProvider.GetBearerAsync(call.AuthMode, cancellationToken).ConfigureAwait(false);
                if (!tokenResult.Ok)
                {
                    await _activityLog.LogWarnAsync(category, tokenResult.UserMessage ?? "Token no disponible", null, cancellationToken)
                        .ConfigureAwait(false);
                    return new DrrApiOperationResult(false, tokenResult.UserMessage, null, null, null, null, null);
                }
                bearer = tokenResult.BearerValue;
            }

            if (!string.IsNullOrEmpty(bearer))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        }

        if (call.UseIdempotencyKey)
            request.Headers.TryAddWithoutValidation("Idempotency-Key", Guid.NewGuid().ToString());

        if (call.Body is not null &&
            call.Method != HttpMethod.Get &&
            call.Method != HttpMethod.Head)
        {
            request.Content = new StringContent(call.Body, Encoding.UTF8, call.ContentType);
        }

        var client = _httpClientFactory.CreateClient("DrrApi");
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _activityLog.LogErrorAsync(category, ex, "Fallo de red", cancellationToken).ConfigureAwait(false);
            return new DrrApiOperationResult(
                false,
                "No se pudo contactar la API (red o CORS).",
                null, null, null, null, null);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var snippet = Truncate(body);
        var contentType = response.Content.Headers.ContentType?.ToString() ?? "(sin Content-Type)";
        var reason = response.ReasonPhrase ?? "";
        var status = (int)response.StatusCode;

        if (!response.IsSuccessStatusCode)
        {
            var userMsg = $"La API respondió {status} {reason}.";
            await _activityLog.LogWarnAsync(category, userMsg, snippet, cancellationToken).ConfigureAwait(false);
            _logger.LogWarning("API {Method} {Path} -> {Status}", call.Method, path, status);
            return new DrrApiOperationResult(false, userMsg, status, reason, contentType, snippet, body);
        }

        await _activityLog.LogInfoAsync(category, $"HTTP {status} OK", $"Content-Type: {contentType}", cancellationToken)
            .ConfigureAwait(false);
        return new DrrApiOperationResult(true, null, status, reason, contentType, snippet, body);
    }

    private static string Truncate(string body, int max = 800)
    {
        if (string.IsNullOrEmpty(body))
            return "(vacío)";
        var t = body.Trim();
        if (t.Length <= max)
            return t;
        return t[..max] + "… (truncado)";
    }
}
