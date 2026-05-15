using System.Text.Json;
using Microsoft.JSInterop;
using WebAPI.Models.DrrApi;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services;

/// <summary>Guarda preferencias de grilla en <c>localStorage</c> vía <c>drrJsonGrid.js</c>.</summary>
public sealed class JsonGridLayoutStore : IJsonGridLayoutStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IJSRuntime _js;

    public JsonGridLayoutStore(IJSRuntime js) => _js = js;

    public async Task<JsonGridLayoutPreferences?> LoadAsync(string gridKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("drrJsonGrid.loadLayout", cancellationToken, gridKey)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(json))
                return null;
            return JsonSerializer.Deserialize<JsonGridLayoutPreferences>(json, JsonOptions);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested == false)
        {
            return null;
        }
    }

    public async Task SaveAsync(string gridKey, JsonGridLayoutPreferences preferences, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(preferences, JsonOptions);
            await _js.InvokeVoidAsync("drrJsonGrid.saveLayout", cancellationToken, gridKey, json).ConfigureAwait(false);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested == false)
        {
            // ignorar
        }
    }
}
