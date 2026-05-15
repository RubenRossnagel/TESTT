namespace WebAPI.Models.DrrApi;

/// <summary>Petición HTTP hacia la API DRR (ruta relativa a la base configurada).</summary>
public sealed class DrrApiCall
{
    public required HttpMethod Method { get; init; }
    public required string RelativePath { get; init; }
    public DrrApiAuthMode AuthMode { get; init; } = DrrApiAuthMode.DeveloperUser;
    public bool UseIdempotencyKey { get; init; }
    public string? Body { get; init; }
    public string ContentType { get; init; } = "application/json";
    public IDictionary<string, string?>? QueryParameters { get; init; }
    /// <summary>Categoría para el registro de actividad (ej. Api.Empresa.GET).</summary>
    public string? LogCategory { get; init; }
}
