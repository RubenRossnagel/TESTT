namespace WebAPI.Models.DrrApi;

/// <summary>Resultado crudo de una llamada HTTP a la API DRR (para UI y depuración).</summary>
public sealed record DrrApiOperationResult(
    bool Ok,
    string? UserMessage,
    int? HttpStatus,
    string? ResponseReasonPhrase,
    string? ResponseContentType,
    string? ResponseSnippet,
    string? FullResponseBody);
