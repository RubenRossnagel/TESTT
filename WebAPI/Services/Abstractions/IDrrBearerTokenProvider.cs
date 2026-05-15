using WebAPI.Models.DrrApi;

namespace WebAPI.Services.Abstractions;

/// <summary>Resuelve el valor Bearer según cookies de sesión y el modo requerido por el endpoint.</summary>
public interface IDrrBearerTokenProvider
{
    Task<DrrBearerTokenResult> GetBearerAsync(DrrApiAuthMode mode, CancellationToken cancellationToken = default);
}

public sealed record DrrBearerTokenResult(bool Ok, string? BearerValue, string? UserMessage);
