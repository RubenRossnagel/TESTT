using System.Text.Json;

namespace WebAPI.Services;

/// <summary>
/// La API puede devolver el token como texto plano, JSON string u objeto (a veces con PascalCase o anidado en "data").
/// El paso 2 fallaba en algunos entornos si solo se buscaba la propiedad "token" en minúsculas.
/// </summary>
internal static class TokenResponseReader
{
    private static readonly string[] TokenPropertyNames =
    [
        "token", "access_token", "accessToken", "Token", "AccessToken", "jwt", "Jwt"
    ];

    public static string? TryParseToken(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var t = raw.Trim().TrimStart('\uFEFF');
        if (string.IsNullOrEmpty(t))
            return null;

        if (t.Length >= 2 && t[0] == '"' && t[^1] == '"')
        {
            try
            {
                var s = JsonSerializer.Deserialize<string>(t);
                return NormalizeBearer(s);
            }
            catch
            {
                return NormalizeBearer(t.Trim('"'));
            }
        }

        try
        {
            using var doc = JsonDocument.Parse(t);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.String)
                return NormalizeBearer(root.GetString());

            if (root.ValueKind == JsonValueKind.Object)
            {
                var fromRoot = ExtractTokenFromObject(root);
                if (!string.IsNullOrWhiteSpace(fromRoot))
                    return NormalizeBearer(fromRoot);

                if (TryGetPropertyIgnoreCase(root, "data", out var data))
                {
                    if (data.ValueKind == JsonValueKind.String)
                        return NormalizeBearer(data.GetString());
                    if (data.ValueKind == JsonValueKind.Object)
                    {
                        var fromData = ExtractTokenFromObject(data);
                        if (!string.IsNullOrWhiteSpace(fromData))
                            return NormalizeBearer(fromData);
                    }
                }

                // JSON objeto reconocible pero sin token: no devolver el JSON entero como si fuera el token
                return null;
            }

            return null;
        }
        catch (JsonException)
        {
            // Cuerpo no JSON: usar como texto plano
        }

        return NormalizeBearer(t);
    }

    private static string? ExtractTokenFromObject(JsonElement obj)
    {
        foreach (var name in TokenPropertyNames)
        {
            if (!TryGetPropertyIgnoreCase(obj, name, out var prop))
                continue;
            if (prop.ValueKind == JsonValueKind.String)
                return prop.GetString();
        }

        foreach (var p in obj.EnumerateObject())
        {
            if (p.Name.Contains("token", StringComparison.OrdinalIgnoreCase) &&
                p.Value.ValueKind == JsonValueKind.String)
                return p.Value.GetString();
        }

        return null;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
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

    private static string? NormalizeBearer(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return token;
        var s = token.Trim();
        if (s.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            s = s["Bearer ".Length..].Trim();
        return string.IsNullOrEmpty(s) ? null : s;
    }
}
