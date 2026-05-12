using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Options;
using WebAPI.Configuration;
using WebAPI.Models;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services;

/// <summary>
/// Implementa las llamadas HTTP a /Auth/TokenDeveloper y /Auth/TokenUser usando el cliente "DrrApi".
/// </summary>
public sealed class DrrAuthService : IDrrAuthService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IActivityLog _activityLog;
    private readonly ILogger<DrrAuthService> _logger;
    private readonly IOptions<DrrApiOptions> _options;

    public DrrAuthService(
        IHttpClientFactory httpClientFactory,
        IActivityLog activityLog,
        ILogger<DrrAuthService> logger,
        IOptions<DrrApiOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _activityLog = activityLog;
        _logger = logger;
        _options = options;
    }

    public async Task<AuthOperationResult> RequestDeveloperTokenAsync(string companyToken, string user, string password, CancellationToken cancellationToken = default)
    {
        const string category = "Auth.TokenDeveloper";
        await _activityLog.LogInfoAsync(category, "Inicio solicitud DeveloperToken", $"BaseUrl={_options.Value.BaseUrl}", cancellationToken).ConfigureAwait(false);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "Auth/TokenDeveloper");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", companyToken.Trim());
            request.Content = JsonContent.Create(new TokenRequest
            {
                User = (user ?? string.Empty).Trim(),
                Pwd = (password ?? string.Empty).Trim()
            });

            return await SendTokenRequestAsync(request, category, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _activityLog.LogErrorAsync(category, ex, "Excepción no controlada en RequestDeveloperTokenAsync", cancellationToken).ConfigureAwait(false);
            return new AuthOperationResult(false, null, "Error inesperado. Ver Registro de actividad.", null, null, null, null, null);
        }
    }

    public async Task<AuthOperationResult> RequestUserTokenAsync(string developerToken, string user, string password, CancellationToken cancellationToken = default)
    {
        const string category = "Auth.TokenUser";
        await _activityLog.LogInfoAsync(category, "Inicio solicitud UserToken", null, cancellationToken).ConfigureAwait(false);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "Auth/TokenUser");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", developerToken.Trim());
            request.Content = JsonContent.Create(new TokenRequest
            {
                User = (user ?? string.Empty).Trim(),
                Pwd = (password ?? string.Empty).Trim()
            });

            return await SendTokenRequestAsync(request, category, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _activityLog.LogErrorAsync(category, ex, "Excepción no controlada en RequestUserTokenAsync", cancellationToken).ConfigureAwait(false);
            return new AuthOperationResult(false, null, "Error inesperado. Ver Registro de actividad.", null, null, null, null, null);
        }
    }

    private async Task<AuthOperationResult> SendTokenRequestAsync(HttpRequestMessage request, string category, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("DrrApi");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _activityLog.LogErrorAsync(category, ex, "Fallo de red al llamar a la API", cancellationToken).ConfigureAwait(false);
            return new AuthOperationResult(false, null, "No se pudo contactar la API (red o CORS). Revise la consola del navegador y DOCUMENTACION.md.", null, null, null, null, null);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var snippet = TruncateForLog(body);
        var contentType = response.Content.Headers.ContentType?.ToString() ?? "(sin Content-Type)";
        var reason = response.ReasonPhrase ?? "";

        if (!response.IsSuccessStatusCode)
        {
            var userMsg = $"La API respondió {(int)response.StatusCode} {reason}.";
            await _activityLog.LogWarnAsync(category, userMsg, snippet, cancellationToken).ConfigureAwait(false);
            _logger.LogWarning("Token request failed: {Status} Body: {Body}", (int)response.StatusCode, snippet);
            return new AuthOperationResult(false, null, userMsg, (int)response.StatusCode, snippet, body, contentType, reason);
        }

        var token = TokenResponseReader.TryParseToken(body);
        if (string.IsNullOrWhiteSpace(token))
        {
            var detalle = $"Content-Type: {contentType}\nPrimeros caracteres del cuerpo (revisar formato JSON de la API).";
            await _activityLog.LogWarnAsync(category, "Respuesta 200 sin token reconocible", $"{detalle}\n---\n{snippet}", cancellationToken).ConfigureAwait(false);
            return new AuthOperationResult(false, null, "Respuesta vacía o formato de token no reconocido. Revise el registro (Content-Type y cuerpo truncado).", (int)response.StatusCode, snippet, body, contentType, reason);
        }

        // No registrar el token completo en la bitácora (solo longitud / prefijo).
        await _activityLog.LogInfoAsync(category, "Token obtenido correctamente", $"Longitud={token.Length}", cancellationToken).ConfigureAwait(false);
        return new AuthOperationResult(true, token, null, (int)response.StatusCode, null, body, contentType, reason);
    }

    private static string TruncateForLog(string body, int max = 800)
    {
        if (string.IsNullOrEmpty(body))
            return "(vacío)";
        var t = body.Trim();
        if (t.Length <= max)
            return t;
        var sb = new StringBuilder(max + 32);
        sb.Append(t.AsSpan(0, max));
        sb.Append("… (truncado)");
        return sb.ToString();
    }
}
