using System.Text.Json;
using WebAPI.Models.DrrApi;

namespace WebAPI.Infrastructure;

/// <summary>
/// Convierte respuestas JSON de la API DRR en filas/columnas para <see cref="Components.JsonDataGridModal"/>.
/// Busca un array en propiedades típicas (<c>data</c>, <c>items</c>, etc.) o en la raíz.
/// </summary>
public static class JsonTabularDataParser
{
    private static readonly string[] DataPropertyNames =
        ["data", "Data", "response", "Response", "items", "Items", "results", "Results"];

    /// <summary>Columnas escalares que conviene mostrar primero en listados de productos.</summary>
    private static readonly string[] PreferredColumnOrder =
    [
        "id", "productoID", "codigo", "codigoInterno", "codigoBarra", "nombre", "descripcion",
        "rubroCodigo", "marca", "precioCompra", "precioCosto", "precioVenta", "stock",
        "productoTipoID", "activo", "habilitado"
    ];

    public static bool TryParse(string? json, out TabularDataSet? dataSet, out string? errorMessage)
    {
        dataSet = null;
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            errorMessage = "No hay cuerpo JSON para mostrar.";
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!TryResolveArray(root, out var array, out var hint))
            {
                errorMessage = "No se encontró una lista de objetos (p. ej. propiedad \"data\").";
                return false;
            }

            if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() == 0)
            {
                errorMessage = "La lista está vacía.";
                return false;
            }

            var columnSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var columnComplex = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var rows = new List<IReadOnlyDictionary<string, TabularCellValue>>();

            foreach (var item in array.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                    continue;

                var row = new Dictionary<string, TabularCellValue>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in item.EnumerateObject())
                {
                    columnSet.Add(prop.Name);
                    var cell = JsonGridCellFormatter.Format(prop.Value);
                    row[prop.Name] = cell;
                    if (cell.IsComplex)
                        columnComplex[prop.Name] = true;
                }

                if (row.Count > 0)
                    rows.Add(row);
            }

            if (rows.Count == 0)
            {
                errorMessage = "Ningún elemento de la lista es un objeto con propiedades.";
                return false;
            }

            var columns = OrderColumns(columnSet);
            var meta = BuildColumnMeta(columns, columnComplex);

            dataSet = new TabularDataSet
            {
                Columns = columns,
                Rows = rows,
                ColumnMeta = meta,
                SourceHint = hint
            };
            return true;
        }
        catch (JsonException ex)
        {
            errorMessage = $"JSON inválido: {ex.Message}";
            return false;
        }
    }

    private static List<string> OrderColumns(HashSet<string> columnSet)
    {
        var ordered = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var preferred in PreferredColumnOrder)
        {
            if (columnSet.Contains(preferred) && seen.Add(preferred))
                ordered.Add(preferred);
        }

        foreach (var col in columnSet.OrderBy(c => c, StringComparer.OrdinalIgnoreCase))
        {
            if (seen.Add(col))
                ordered.Add(col);
        }

        return ordered;
    }

    private static Dictionary<string, TabularColumnMeta> BuildColumnMeta(
        IReadOnlyList<string> columns,
        Dictionary<string, bool> columnComplex)
    {
        var meta = new Dictionary<string, TabularColumnMeta>(StringComparer.OrdinalIgnoreCase);
        foreach (var col in columns)
        {
            // Columnas con arrays/objetos (p. ej. presentaciones) ocultas por defecto; se resumen si el usuario las activa.
            var isComplex = columnComplex.TryGetValue(col, out var c) && c;
            meta[col] = new TabularColumnMeta
            {
                Name = col,
                IsComplex = isComplex,
                DefaultVisible = !isComplex
            };
        }

        return meta;
    }

    private static bool TryResolveArray(JsonElement root, out JsonElement array, out string hint)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            array = root;
            hint = "raíz";
            return true;
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var name in DataPropertyNames)
            {
                if (root.TryGetProperty(name, out var candidate) && candidate.ValueKind == JsonValueKind.Array)
                {
                    array = candidate;
                    hint = name;
                    return true;
                }
            }

            // Un solo objeto: una fila (solo si no tiene hijos complejos en raíz).
            if (HasOnlyScalarOrSimpleProps(root))
            {
                array = JsonDocument.Parse($"[{root.GetRawText()}]").RootElement;
                hint = "objeto único";
                return true;
            }
        }

        array = default;
        hint = "";
        return false;
    }

    private static bool HasOnlyScalarOrSimpleProps(JsonElement obj)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (prop.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
                return false;
        }
        return true;
    }
}
