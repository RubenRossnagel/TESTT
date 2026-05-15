namespace WebAPI.Helpers;

/// <summary>Clases CSS Bootstrap/Swagger por verbo HTTP (explorador API).</summary>
public static class HttpMethodStyle
{
    public static string BadgeClass(string method) =>
        method.ToUpperInvariant() switch
        {
            "GET" => "api-method-badge api-method-get",
            "POST" => "api-method-badge api-method-post",
            "PUT" => "api-method-badge api-method-put",
            "PATCH" => "api-method-badge api-method-patch",
            "DELETE" => "api-method-badge api-method-delete",
            "HEAD" => "api-method-badge api-method-head",
            "OPTIONS" => "api-method-badge api-method-options",
            _ => "api-method-badge api-method-default"
        };
}
