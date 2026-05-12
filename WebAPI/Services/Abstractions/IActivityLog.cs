using WebAPI.Models;

namespace WebAPI.Services.Abstractions;

/// <summary>
/// Bitácora de movimientos y errores para depuración y mejora continua (SOLID: responsabilidad única).
/// </summary>
public interface IActivityLog
{
    /// <summary>Carga desde localStorage la primera vez; idempotente.</summary>
    Task EnsureInitializedAsync(CancellationToken cancellationToken = default);

    /// <summary>Entradas ordenadas de la más reciente a la más antigua.</summary>
    IReadOnlyList<ActivityLogEntry> GetEntriesNewestFirst();

    Task LogInfoAsync(string category, string message, string? detail = null, CancellationToken cancellationToken = default);

    Task LogWarnAsync(string category, string message, string? detail = null, CancellationToken cancellationToken = default);

    /// <summary>Registra excepción y contexto; no debe escribir tokens en claro.</summary>
    Task LogErrorAsync(string category, Exception exception, string? contexto = null, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}
