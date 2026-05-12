using System.Text.Json.Serialization;

namespace WebAPI.Models;

/// <summary>
/// Cuerpo de POST /Auth/TokenDeveloper y /Auth/TokenUser (esquema Swagger TokenRequest).
/// </summary>
public sealed class TokenRequest
{
    [JsonPropertyName("user")]
    public string? User { get; set; }

    [JsonPropertyName("pwd")]
    public string? Pwd { get; set; }

    [JsonPropertyName("usePublicLogin")]
    public bool UsePublicLogin { get; set; }
}
