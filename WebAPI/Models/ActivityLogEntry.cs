namespace WebAPI.Models;

/// <summary>
/// Una línea del registro de actividad (persistida en memoria y localStorage).
/// </summary>
public sealed class ActivityLogEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Information, Warning, Error</summary>
    public string Level { get; set; } = "Information";

    public string Category { get; set; } = "";

    public string Message { get; set; } = "";

    /// <summary>Detalle técnico o excepción (no incluir secretos completos).</summary>
    public string? Detail { get; set; }
}
