using System.Text;
using System.Text.Json;
using WebAPI.Models.DrrApi;

namespace WebAPI.Infrastructure;

/// <summary>
/// Convierte valores JSON (escalares, objetos, arrays) en texto legible para celdas de grilla.
/// Evita volcar JSON crudo en columnas como <c>presentaciones</c>, que rompe el layout.
/// </summary>
internal static class JsonGridCellFormatter
{
    private const int MaxDisplayLength = 140;
    private const int MaxTooltipLength = 2000;
    private const int MaxArrayItemsToSummarize = 3;

    /// <summary>Propiedades útiles al resumir objetos anidados (productos, presentaciones, etc.).</summary>
    private static readonly string[] SummaryPropertyPriority =
    [
        "nombre", "descripcion", "codigo", "codigoBarra", "codigoInterno",
        "productoID", "productoPresentacionID", "presentacionID", "presentacionNombre",
        "fracciones", "stock", "precio", "precioVenta", "cantidad", "unidad"
    ];

    public static TabularCellValue Format(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.String => TabularCellValue.Simple(Truncate(value.GetString() ?? "", MaxDisplayLength)),
            JsonValueKind.Number => TabularCellValue.Simple(value.GetRawText()),
            JsonValueKind.True => TabularCellValue.Simple("true"),
            JsonValueKind.False => TabularCellValue.Simple("false"),
            JsonValueKind.Null => TabularCellValue.Simple(""),
            JsonValueKind.Array => FormatArray(value),
            JsonValueKind.Object => FormatObject(value),
            _ => TabularCellValue.Simple("")
        };
    }

    private static TabularCellValue FormatArray(JsonElement array)
    {
        var length = array.GetArrayLength();
        if (length == 0)
            return TabularCellValue.Simple("—");

        var first = array[0];
        if (first.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
        {
            var items = array.EnumerateArray()
                .Take(8)
                .Select(FormatScalar)
                .ToList();
            var display = string.Join(", ", items);
            if (length > 8)
                display += $" … (+{length - 8})";
            return WrapComplex(display, array.GetRawText());
        }

        if (first.ValueKind == JsonValueKind.Object)
        {
            var sb = new StringBuilder();
            sb.Append(length).Append(length == 1 ? " ítem: " : " ítems: ");
            var i = 0;
            foreach (var el in array.EnumerateArray())
            {
                if (i >= MaxArrayItemsToSummarize)
                {
                    sb.Append('…');
                    break;
                }
                if (i > 0)
                    sb.Append(" | ");
                sb.Append(SummarizeObject(el));
                i++;
            }
            return WrapComplex(Truncate(sb.ToString(), MaxDisplayLength), array.GetRawText());
        }

        return WrapComplex($"{length} elemento(s)", array.GetRawText());
    }

    private static TabularCellValue FormatObject(JsonElement obj)
    {
        var summary = SummarizeObject(obj);
        return WrapComplex(Truncate(summary, MaxDisplayLength), obj.GetRawText());
    }

    private static string SummarizeObject(JsonElement obj)
    {
        if (obj.ValueKind != JsonValueKind.Object)
            return FormatScalar(obj);

        var parts = new List<string>();

        foreach (var name in SummaryPropertyPriority)
        {
            if (!TryGetProperty(obj, name, out var prop))
                continue;
            if (prop.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                continue;
            parts.Add($"{name}={FormatScalar(prop)}");
            if (parts.Count >= 5)
                break;
        }

        if (parts.Count == 0)
        {
            foreach (var p in obj.EnumerateObject())
            {
                if (p.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    continue;
                parts.Add($"{p.Name}={FormatScalar(p.Value)}");
                if (parts.Count >= 4)
                    break;
            }
        }

        return parts.Count == 0 ? "{…}" : string.Join(", ", parts);
    }

    private static string FormatScalar(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? "",
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => "",
            _ => value.GetRawText()
        };

    private static TabularCellValue WrapComplex(string display, string raw)
    {
        var tooltip = raw.Length > MaxTooltipLength ? raw[..MaxTooltipLength] + "…" : raw;
        return TabularCellValue.Complex(display, tooltip);
    }

    private static string Truncate(string text, int max)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= max)
            return text;
        return text[..max] + "…";
    }

    private static bool TryGetProperty(JsonElement obj, string name, out JsonElement value)
    {
        foreach (var p in obj.EnumerateObject())
        {
            if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}
