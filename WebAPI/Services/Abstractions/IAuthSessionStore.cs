using WebAPI.Models;

namespace WebAPI.Services.Abstractions;

/// <summary>
/// Persistencia de sesión en cookies del mismo origen (Blazor WASM no puede usar HttpOnly).
/// </summary>
public interface IAuthSessionStore
{
    /// <summary>Días de vida de las cookies; por defecto 7.</summary>
    int CookieDays { get; }

    Task<LoginSessionSnapshot> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(LoginSessionSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>Quita UserToken y usuario API guardados; mantiene sesión de desarrollador.</summary>
    Task ClearUserSessionAsync(CancellationToken cancellationToken = default);

    /// <summary>Quita company, desarrollador y usuario (toda la cadena de auth).</summary>
    Task ClearDeveloperSessionAsync(CancellationToken cancellationToken = default);

    /// <summary>Elimina todas las cookies de sesión de la app.</summary>
    Task ClearAllAsync(CancellationToken cancellationToken = default);
}
