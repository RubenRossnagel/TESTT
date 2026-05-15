namespace WebAPI.Models.DrrApi;

/// <summary>Datos tabulares extraídos de un JSON de respuesta API (p. ej. array en "data").</summary>
public sealed class TabularDataSet
{
    public required IReadOnlyList<string> Columns { get; init; }
    public required IReadOnlyList<IReadOnlyDictionary<string, TabularCellValue>> Rows { get; init; }
    public required IReadOnlyDictionary<string, TabularColumnMeta> ColumnMeta { get; init; }
    public string? SourceHint { get; init; }
}
