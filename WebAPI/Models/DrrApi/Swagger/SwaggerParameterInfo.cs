namespace WebAPI.Models.DrrApi.Swagger;

public sealed class SwaggerParameterInfo
{
    public required string Name { get; init; }
    public required string In { get; init; }
    public bool Required { get; init; }
    public string? Description { get; init; }
    public string? SchemaType { get; init; }
    public string? SchemaFormat { get; init; }
    public string? DefaultValue { get; init; }
}
