using System.Text.Json;
using Microsoft.JSInterop;
using WebAPI.Models;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services;

/// <summary>
/// Persiste el registro en localStorage del navegador para conservarlo entre recargas (Blazor WASM).
/// </summary>
public sealed class ActivityLogService : IActivityLog
{
    private const string StorageKey = "drr_webapi_activity_log";
    private const int MaxEntries = 500;

    private readonly IJSRuntime _js;
    private readonly ILogger<ActivityLogService> _logger;
    private readonly List<ActivityLogEntry> _entries = [];
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    public ActivityLogService(IJSRuntime js, ILogger<ActivityLogService> logger)
    {
        _js = js;
        _logger = logger;
    }

    public async Task EnsureInitializedAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
            return;

        await _initLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized)
                return;

            try
            {
                var json = await _js.InvokeAsync<string?>("localStorage.getItem", cancellationToken, StorageKey)
                    .ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    var list = JsonSerializer.Deserialize<List<ActivityLogEntry>>(json);
                    if (list is { Count: > 0 })
                    {
                        _entries.Clear();
                        _entries.AddRange(list);
                    }
                }
            }
            catch (Exception ex) when (ex is JSException or JsonException or InvalidOperationException)
            {
                _logger.LogWarning(ex, "No se pudo cargar el registro desde localStorage.");
            }

            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public IReadOnlyList<ActivityLogEntry> GetEntriesNewestFirst()
    {
        lock (_entries)
            return _entries.OrderByDescending(e => e.TimestampUtc).ToList();
    }

    public async Task LogInfoAsync(string category, string message, string? detail = null, CancellationToken cancellationToken = default)
    {
        await AddAsync("Information", category, message, detail, cancellationToken).ConfigureAwait(false);
    }

    public async Task LogWarnAsync(string category, string message, string? detail = null, CancellationToken cancellationToken = default)
    {
        await AddAsync("Warning", category, message, detail, cancellationToken).ConfigureAwait(false);
    }

    public async Task LogErrorAsync(string category, Exception exception, string? contexto = null, CancellationToken cancellationToken = default)
    {
        var msg = string.IsNullOrWhiteSpace(contexto) ? exception.Message : $"{contexto}: {exception.Message}";
        var detail = exception.ToString();
        await AddAsync("Error", category, msg, detail, cancellationToken).ConfigureAwait(false);
        _logger.LogError(exception, "Registro de actividad: {Category}", category);
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _entries.Clear();
        try
        {
            await _js.InvokeVoidAsync("localStorage.removeItem", cancellationToken, StorageKey).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "No se pudo limpiar localStorage.");
        }
    }

    private async Task AddAsync(string level, string category, string message, string? detail, CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(false);

        var entry = new ActivityLogEntry
        {
            Level = level,
            Category = category,
            Message = message,
            Detail = detail
        };

        lock (_entries)
        {
            _entries.Add(entry);
            while (_entries.Count > MaxEntries)
                _entries.RemoveAt(0);
        }

        try
        {
            List<ActivityLogEntry> snapshot;
            lock (_entries)
                snapshot = [.. _entries];

            var json = JsonSerializer.Serialize(snapshot);
            await _js.InvokeVoidAsync("localStorage.setItem", cancellationToken, StorageKey, json).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "No se pudo persistir el registro en localStorage.");
        }
    }
}
