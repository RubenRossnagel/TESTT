using System.Text.Json.Serialization;

namespace WebAPI.Models.DrrApi;

/// <summary>Respuesta simple (un objeto o lista en data).</summary>
public sealed class SimpleApiResponse<T>
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public T? Data { get; set; }
}
