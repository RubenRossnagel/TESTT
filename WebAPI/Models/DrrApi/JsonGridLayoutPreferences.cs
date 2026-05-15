namespace WebAPI.Models.DrrApi;

/// <summary>Layout persistido de la grilla JSON (localStorage).</summary>
public sealed class JsonGridLayoutPreferences
{
    public List<string>? ColumnOrder { get; set; }
    public Dictionary<string, int>? ColumnWidthsPx { get; set; }
    public Dictionary<string, bool>? ColumnVisible { get; set; }
}
