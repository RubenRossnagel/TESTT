using WebAPI.Models.DrrApi.Swagger;

namespace WebAPI.Services.Abstractions;

/// <summary>Catálogo de operaciones desde swagger/v1/swagger.json embebido.</summary>
public interface ISwaggerCatalogService
{
    Task<IReadOnlyList<SwaggerOperationInfo>> GetOperationsAsync(CancellationToken cancellationToken = default);

    Task<string?> GetSchemaExampleJsonAsync(string? schemaRef, CancellationToken cancellationToken = default);
}
