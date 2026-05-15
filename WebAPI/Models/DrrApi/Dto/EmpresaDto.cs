using System.Text.Json.Serialization;

namespace WebAPI.Models.DrrApi.Dto;

public sealed class EmpresaDto
{
    [JsonPropertyName("empresaID")]
    public int EmpresaID { get; set; }

    [JsonPropertyName("razonSocial")]
    public string? RazonSocial { get; set; }
}
