using System.Text.Json;

namespace WebAPI.Infrastructure;

/// <summary>Extrae campos útiles del JSON de respuesta de Auth (TokenDeveloper / TokenUser).</summary>
public static class AuthResponseJsonParser
{
    public static string? TryParseCompanyName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(raw.Trim().TrimStart('\uFEFF'));
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;

            if (TryGetStringProperty(root, "company", out var company))
                return company;

            if (TryGetProperty(root, "data", out var data) && data.ValueKind == JsonValueKind.Object &&
                TryGetStringProperty(data, "company", out company))
                return company;
        }
        catch (JsonException)
        {
            // ignorar
        }

        return null;
    }

    private static bool TryGetProperty(JsonElement obj, string name, out JsonElement value)
    {
        foreach (var p in obj.EnumerateObject())
        {
            if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static bool TryGetStringProperty(JsonElement obj, string name, out string? value)
    {
        if (!TryGetProperty(obj, name, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            value = null;
            return false;
        }

        value = prop.GetString();
        return !string.IsNullOrWhiteSpace(value);
    }
}
