namespace WebAPI.Models.DrrApi;

/// <summary>Resultado al aplicar cambios en el selector de columnas de la grilla.</summary>
public sealed record JsonGridColumnPickerResult(
    IReadOnlyList<string> ColumnOrder,
    IReadOnlyDictionary<string, bool> ColumnVisible,
    bool AutoSave = false);
