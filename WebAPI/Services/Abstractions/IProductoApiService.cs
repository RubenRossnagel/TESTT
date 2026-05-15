using WebAPI.Models.DrrApi;
using WebAPI.Models.DrrApi.Dto;
using WebAPI.Models.DrrApi.Requests;

namespace WebAPI.Services.Abstractions;

public interface IProductoApiService
{
    Task<ApiResult<ApiResponse<ProductoDto>>> ListarProductosAsync(ProductoRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<ApiResponse<object>>> ListarMarcasAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<ApiResponse<object>>> ListarFamiliasAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<ApiResponse<object>>> ListarClasificacionesAsync(CancellationToken cancellationToken = default);
}
