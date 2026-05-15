namespace WebAPI.Models.DrrApi.Swagger;

/// <summary>Operación HTTP descrita en OpenAPI (una fila del explorador).</summary>
public sealed class SwaggerOperationInfo
{
    public required string Tag { get; init; }
    public required string Method { get; init; }
    public required string Path { get; init; }
    public string? Summary { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<SwaggerParameterInfo> Parameters { get; init; } = [];
    public bool HasRequestBody { get; init; }
    public IReadOnlyList<string> RequestBodyContentTypes { get; init; } = [];
    public string? RequestBodySchemaRef { get; init; }
    public bool SuggestsIdempotencyKey { get; init; }
    public DrrApiAuthMode AuthMode { get; init; }

    public string DisplayKey => $"{Method} {Path}";

    public string RelativePath => Path.TrimStart('/');
}
