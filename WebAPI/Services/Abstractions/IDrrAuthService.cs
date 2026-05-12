namespace WebAPI.Services.Abstractions;

/// <summary>
/// Autenticación frente a la API DRR (TokenDeveloper / TokenUser). La UI no usa HttpClient directamente.
/// </summary>
public interface IDrrAuthService
{
    /// <summary>Bearer = CompanyToken (DRR). Devuelve DeveloperToken o null si falla.</summary>
    Task<AuthOperationResult> RequestDeveloperTokenAsync(string companyToken, string user, string password, CancellationToken cancellationToken = default);

    /// <summary>Bearer = DeveloperToken. Devuelve UserToken o null si falla.</summary>
    Task<AuthOperationResult> RequestUserTokenAsync(string developerToken, string user, string password, CancellationToken cancellationToken = default);
}

/// <summary>Resultado de una llamada de token; expone el cuerpo completo para depuración en la UI.</summary>
/// <param name="ResponseSnippet">Cuerpo truncado solo para logs / mensajes breves.</param>
/// <param name="FullResponseBody">Cuerpo HTTP íntegro devuelto por la API (si hubo respuesta).</param>
public sealed record AuthOperationResult(
    bool Ok,
    string? Token,
    string? UserMessage,
    int? HttpStatus,
    string? ResponseSnippet,
    string? FullResponseBody,
    string? ResponseContentType,
    string? ResponseReasonPhrase);
