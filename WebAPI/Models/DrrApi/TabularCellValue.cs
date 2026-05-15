namespace WebAPI.Models.DrrApi;

/// <summary>Valor de celda para la grilla: texto corto en pantalla y detalle opcional en tooltip.</summary>
public readonly record struct TabularCellValue(string Display, string? Tooltip = null, bool IsComplex = false)
{
    public static TabularCellValue Simple(string value) => new(value, null, false);

    public static TabularCellValue Complex(string display, string? full = null) =>
        new(display, full ?? display, true);
}
