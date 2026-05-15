using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace WebAPI.Infrastructure;

/// <summary>Construye query strings desde objetos request (convención AlmaWebApi).</summary>
public static class QueryStringBuilder
{
    public static string FromObject(object? request)
    {
        if (request is null)
            return string.Empty;

        var parts = new List<string>();
        foreach (var prop in request.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead)
                continue;

            var value = prop.GetValue(request);
            if (value is null)
                continue;

            var name = prop.Name;
            AppendValue(parts, name, value);
        }

        return string.Join("&", parts);
    }

    private static void AppendValue(List<string> parts, string name, object value)
    {
        switch (value)
        {
            case string s when !string.IsNullOrEmpty(s):
                parts.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(s)}");
                break;
            case bool b:
                parts.Add($"{Uri.EscapeDataString(name)}={b.ToString().ToLowerInvariant()}");
                break;
            case DateTime dt:
                parts.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(dt.ToString("o", CultureInfo.InvariantCulture))}");
                break;
            case DateTimeOffset dto:
                parts.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(dto.ToString("o", CultureInfo.InvariantCulture))}");
                break;
            case IEnumerable<int> ints:
                foreach (var i in ints)
                    parts.Add($"{Uri.EscapeDataString(name)}={i}");
                break;
            case IEnumerable enumerable when value is not string:
                foreach (var item in enumerable)
                {
                    if (item is not null)
                        AppendValue(parts, name, item);
                }
                break;
            case Enum e:
                parts.Add($"{Uri.EscapeDataString(name)}={Convert.ToInt32(e, CultureInfo.InvariantCulture)}");
                break;
            default:
                parts.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "")}");
                break;
        }
    }

    public static string FromDictionary(IDictionary<string, string?>? parameters)
    {
        if (parameters is null || parameters.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();
        foreach (var (key, val) in parameters)
        {
            if (string.IsNullOrWhiteSpace(key) || val is null)
                continue;
            if (sb.Length > 0)
                sb.Append('&');
            sb.Append(Uri.EscapeDataString(key));
            sb.Append('=');
            sb.Append(Uri.EscapeDataString(val));
        }
        return sb.ToString();
    }
}
