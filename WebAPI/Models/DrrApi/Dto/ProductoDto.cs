using System.Text.Json.Serialization;

namespace WebAPI.Models.DrrApi.Dto;

public sealed class ProductoDto
{
    [JsonPropertyName("codigoID")]
    public int CodigoID { get; set; }

    [JsonPropertyName("descripcionLarga")]
    public string? DescripcionLarga { get; set; }

    [JsonPropertyName("rubroCodigo")]
    public string? RubroCodigo { get; set; }
}
