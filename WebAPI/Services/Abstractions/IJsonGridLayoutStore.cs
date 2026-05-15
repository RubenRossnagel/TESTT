using WebAPI.Models.DrrApi;

namespace WebAPI.Services.Abstractions;

/// <summary>Persistencia del layout de grillas (orden, ancho y visibilidad de columnas).</summary>
public interface IJsonGridLayoutStore
{
    Task<JsonGridLayoutPreferences?> LoadAsync(string gridKey, CancellationToken cancellationToken = default);
    Task SaveAsync(string gridKey, JsonGridLayoutPreferences preferences, CancellationToken cancellationToken = default);
}
