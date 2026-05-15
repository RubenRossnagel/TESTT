using WebAPI.Models.DrrApi;
using WebAPI.Models.DrrApi.Dto;
using WebAPI.Models.DrrApi.Requests;

namespace WebAPI.Services.Abstractions;

public interface IEmpresaApiService
{
    Task<ApiResult<ApiResponse<EmpresaDto>>> ListarEmpresaAsync(EmpresaRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<ApiResponse<EmpresaDto>>> ListarSectorAsync(SectorRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<ApiResponse<object>>> ListarMonedaTipoAsync(CancellationToken cancellationToken = default);
}
