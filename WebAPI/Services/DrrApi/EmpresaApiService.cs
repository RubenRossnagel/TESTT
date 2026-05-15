using WebAPI.Models.DrrApi;
using WebAPI.Models.DrrApi.Dto;
using WebAPI.Models.DrrApi.Requests;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services.DrrApi;

public sealed class EmpresaApiService : IEmpresaApiService
{
    private readonly IDrrApiClient _client;

    public EmpresaApiService(IDrrApiClient client) => _client = client;

    public Task<ApiResult<ApiResponse<EmpresaDto>>> ListarEmpresaAsync(EmpresaRequest request, CancellationToken cancellationToken = default)
        => _client.SendAndDeserializeAsync<ApiResponse<EmpresaDto>>(
            DrrApiCallFactory.Get("Empresa", request), cancellationToken);

    public Task<ApiResult<ApiResponse<EmpresaDto>>> ListarSectorAsync(SectorRequest request, CancellationToken cancellationToken = default)
        => _client.SendAndDeserializeAsync<ApiResponse<EmpresaDto>>(
            DrrApiCallFactory.Get("Empresa/Sector", request), cancellationToken);

    public Task<ApiResult<ApiResponse<object>>> ListarMonedaTipoAsync(CancellationToken cancellationToken = default)
        => _client.SendAndDeserializeAsync<ApiResponse<object>>(
            DrrApiCallFactory.Get("Empresa/MonedaTipo"), cancellationToken);
}
