namespace WebAPI.Models.DrrApi.Requests;

public sealed class SectorRequest
{
    public int? SectorID { get; set; }
    public int? EmpresaID { get; set; }
    public int Include { get; set; }
}
