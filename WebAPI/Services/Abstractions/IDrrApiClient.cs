using WebAPI.Models.DrrApi;

namespace WebAPI.Services.Abstractions;

/// <summary>Cliente HTTP único hacia la API DRR (logging, auth, respuesta completa).</summary>
public interface IDrrApiClient
{
    Task<DrrApiOperationResult> SendAsync(DrrApiCall call, CancellationToken cancellationToken = default);

    /// <summary>Ejecuta con Bearer manual (explorador) en lugar de cookies de sesión.</summary>
    Task<DrrApiOperationResult> SendAsync(DrrApiCall call, string? manualBearer, CancellationToken cancellationToken = default);

    Task<ApiResult<T>> SendAndDeserializeAsync<T>(DrrApiCall call, CancellationToken cancellationToken = default);
}
