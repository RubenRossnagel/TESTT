using WebAPI.Infrastructure;
using WebAPI.Models.DrrApi;

namespace WebAPI.Services.DrrApi;

/// <summary>Construye <see cref="DrrApiCall"/> para servicios tipados.</summary>
internal static class DrrApiCallFactory
{
    public static DrrApiCall Get(string relativePath, object? queryRequest = null, string? logCategory = null)
    {
        var query = ParseQuery(queryRequest);
        return new DrrApiCall
        {
            Method = HttpMethod.Get,
            RelativePath = relativePath,
            QueryParameters = query,
            AuthMode = DrrApiAuthMode.DeveloperUser,
            LogCategory = logCategory ?? $"Api.GET.{relativePath}"
        };
    }

    public static DrrApiCall WithBody(HttpMethod method, string relativePath, string jsonBody, bool idempotency = true)
    {
        return new DrrApiCall
        {
            Method = method,
            RelativePath = relativePath,
            Body = jsonBody,
            AuthMode = DrrApiAuthMode.DeveloperUser,
            UseIdempotencyKey = idempotency,
            LogCategory = $"Api.{method.Method}.{relativePath}"
        };
    }

    private static Dictionary<string, string?>? ParseQuery(object? queryRequest)
    {
        if (queryRequest is null)
            return null;

        var qs = QueryStringBuilder.FromObject(queryRequest);
        if (string.IsNullOrEmpty(qs))
            return null;

        var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in qs.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = pair.IndexOf('=');
            if (idx <= 0)
                continue;
            var key = Uri.UnescapeDataString(pair[..idx]);
            var val = Uri.UnescapeDataString(pair[(idx + 1)..]);
            dict[key] = val;
        }
        return dict;
    }
}
