namespace WebAPI.Models.DrrApi.Requests;

public sealed class ProductoRequest
{
    public string? Search { get; set; }
    public int? CodigoID { get; set; }
    public string? RubroCodigo { get; set; }
    public int? PageNumber { get; set; } = 1;
    public int? PageSize { get; set; } = 50;
}
