using WebAPI.Models.DrrApi;
using WebAPI.Models.DrrApi.Dto;
using WebAPI.Models.DrrApi.Requests;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services.DrrApi;

public sealed class ProductoApiService : IProductoApiService
{
    private readonly IDrrApiClient _client;

    public ProductoApiService(IDrrApiClient client) => _client = client;

    public Task<ApiResult<ApiResponse<ProductoDto>>> ListarProductosAsync(ProductoRequest request, CancellationToken cancellationToken = default)
        => _client.SendAndDeserializeAsync<ApiResponse<ProductoDto>>(
            DrrApiCallFactory.Get("Producto", request), cancellationToken);

    public Task<ApiResult<ApiResponse<object>>> ListarMarcasAsync(CancellationToken cancellationToken = default)
        => _client.SendAndDeserializeAsync<ApiResponse<object>>(
            DrrApiCallFactory.Get("Producto/Marca"), cancellationToken);

    public Task<ApiResult<ApiResponse<object>>> ListarFamiliasAsync(CancellationToken cancellationToken = default)
        => _client.SendAndDeserializeAsync<ApiResponse<object>>(
            DrrApiCallFactory.Get("Producto/Familia"), cancellationToken);

    public Task<ApiResult<ApiResponse<object>>> ListarClasificacionesAsync(CancellationToken cancellationToken = default)
        => _client.SendAndDeserializeAsync<ApiResponse<object>>(
            DrrApiCallFactory.Get("Producto/Clasificacion"), cancellationToken);
}
