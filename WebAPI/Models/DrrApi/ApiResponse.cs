using System.Text.Json.Serialization;

namespace WebAPI.Models.DrrApi;

/// <summary>Envoltorio paginado habitual de la API DRR.</summary>
public sealed class ApiResponse<T>
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("pageNumber")]
    public int PageNumber { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }

    [JsonPropertyName("totalPages")]
    public int TotalPages { get; set; }

    [JsonPropertyName("totalRecords")]
    public int TotalRecords { get; set; }

    [JsonPropertyName("data")]
    public List<T>? Data { get; set; }

    public bool IsApiError =>
        string.Equals(Status, "error", StringComparison.OrdinalIgnoreCase);
}
