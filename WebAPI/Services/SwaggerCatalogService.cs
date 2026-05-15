using System.Text.Json;
using WebAPI.Models.DrrApi;
using WebAPI.Models.DrrApi.Swagger;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services;

/// <summary>Lee y parsea el OpenAPI embebido en wwwroot/swagger/v1/swagger.json.</summary>
public sealed class SwaggerCatalogService : ISwaggerCatalogService
{
    private const string SwaggerRelativePath = "swagger/v1/swagger.json";
    private static readonly string[] HttpVerbs = ["get", "post", "put", "patch", "delete", "head", "options"];

    private readonly HttpClient _http;
    private readonly ILogger<SwaggerCatalogService> _logger;
    private IReadOnlyList<SwaggerOperationInfo>? _cache;
    private JsonDocument? _document;

    public SwaggerCatalogService(HttpClient http, ILogger<SwaggerCatalogService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SwaggerOperationInfo>> GetOperationsAsync(CancellationToken cancellationToken = default)
    {
        if (_cache is not null)
            return _cache;

        await EnsureDocumentAsync(cancellationToken).ConfigureAwait(false);
        if (_document is null)
            return [];

        var list = new List<SwaggerOperationInfo>();
        if (!_document.RootElement.TryGetProperty("paths", out var paths))
            return [];

        foreach (var pathProp in paths.EnumerateObject())
        {
            var path = pathProp.Name;
            foreach (var verb in HttpVerbs)
            {
                if (!pathProp.Value.TryGetProperty(verb, out var op))
                    continue;

                list.Add(ParseOperation(path, verb.ToUpperInvariant(), op));
            }
        }

        _cache = list
            .OrderBy(o => o.Tag, StringComparer.OrdinalIgnoreCase)
            .ThenBy(o => o.Path, StringComparer.OrdinalIgnoreCase)
            .ThenBy(o => o.Method, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _logger.LogInformation("Catálogo Swagger cargado: {Count} operaciones.", _cache.Count);
        return _cache;
    }

    public async Task<string?> GetSchemaExampleJsonAsync(string? schemaRef, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(schemaRef))
            return "{}";

        await EnsureDocumentAsync(cancellationToken).ConfigureAwait(false);
        if (_document is null)
            return "{}";

        var name = schemaRef.Trim().Split('/').LastOrDefault();
        if (string.IsNullOrEmpty(name))
            return "{}";

        if (!_document.RootElement.TryGetProperty("components", out var components) ||
            !components.TryGetProperty("schemas", out var schemas) ||
            !schemas.TryGetProperty(name, out var schema))
            return "{\n  /* schema: " + name + " */\n}";

        return BuildExampleFromSchema(schema, schemas, 0);
    }

    private async Task EnsureDocumentAsync(CancellationToken cancellationToken)
    {
        if (_document is not null)
            return;

        try
        {
            var json = await _http.GetStringAsync(SwaggerRelativePath, cancellationToken).ConfigureAwait(false);
            _document = JsonDocument.Parse(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo cargar {Path}", SwaggerRelativePath);
        }
    }

    private static SwaggerOperationInfo ParseOperation(string path, string method, JsonElement op)
    {
        var tag = "General";
        if (op.TryGetProperty("tags", out var tags) && tags.GetArrayLength() > 0)
            tag = tags[0].GetString() ?? tag;

        var summary = op.TryGetProperty("summary", out var s) ? s.GetString() : null;
        var description = op.TryGetProperty("description", out var d) ? d.GetString() : null;
        var combined = $"{summary} {description}";

        var parameters = new List<SwaggerParameterInfo>();
        if (op.TryGetProperty("parameters", out var paramArr))
        {
            foreach (var p in paramArr.EnumerateArray())
            {
                parameters.Add(new SwaggerParameterInfo
                {
                    Name = p.GetProperty("name").GetString() ?? "",
                    In = p.GetProperty("in").GetString() ?? "query",
                    Required = p.TryGetProperty("required", out var req) && req.GetBoolean(),
                    Description = p.TryGetProperty("description", out var pd) ? pd.GetString() : null,
                    SchemaType = GetSchemaType(p),
                    SchemaFormat = GetSchemaFormat(p),
                    DefaultValue = GetSchemaDefault(p)
                });
            }
        }

        string? bodySchemaRef = null;
        var bodyTypes = new List<string>();
        var hasBody = false;
        if (op.TryGetProperty("requestBody", out var rb))
        {
            hasBody = true;
            if (rb.TryGetProperty("content", out var content))
            {
                foreach (var ct in content.EnumerateObject())
                {
                    bodyTypes.Add(ct.Name);
                    if (bodySchemaRef is null)
                        bodySchemaRef = GetSchemaRef(ct.Value);
                }
            }
        }

        var suggestsIdempotency =
            combined.Contains("Idempotency-Key", StringComparison.OrdinalIgnoreCase) ||
            (method is "POST" or "PUT" or "PATCH" or "DELETE" && hasBody &&
             !path.Contains("Auth/Token", StringComparison.OrdinalIgnoreCase));

        var authMode = InferAuthMode(path, method, combined);

        return new SwaggerOperationInfo
        {
            Tag = tag,
            Method = method,
            Path = path,
            Summary = summary,
            Description = description,
            Parameters = parameters,
            HasRequestBody = hasBody,
            RequestBodyContentTypes = bodyTypes,
            RequestBodySchemaRef = bodySchemaRef,
            SuggestsIdempotencyKey = suggestsIdempotency,
            AuthMode = authMode
        };
    }

    private static DrrApiAuthMode InferAuthMode(string path, string method, string text)
    {
        if (text.Contains("TokenApp", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/GrupoDeCompra", StringComparison.OrdinalIgnoreCase))
            return DrrApiAuthMode.App;

        if (path.Contains("TokenDeveloper", StringComparison.OrdinalIgnoreCase) ||
            (path.Contains("Developer/Empresas", StringComparison.OrdinalIgnoreCase) ||
             path.Contains("developer/empresas", StringComparison.OrdinalIgnoreCase)))
            return DrrApiAuthMode.Company;

        if (path.Contains("TokenUser", StringComparison.OrdinalIgnoreCase))
            return DrrApiAuthMode.Developer;

        if (text.Contains("TokenDev.TokenUser", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Bearer: TokenDev.TokenUser", StringComparison.OrdinalIgnoreCase))
            return DrrApiAuthMode.DeveloperUser;

        if (text.Contains("Bearer: TokenDev", StringComparison.OrdinalIgnoreCase) &&
            !text.Contains("TokenUser", StringComparison.OrdinalIgnoreCase))
            return DrrApiAuthMode.Developer;

        if (text.Contains("Token DRR", StringComparison.OrdinalIgnoreCase))
            return DrrApiAuthMode.Company;

        if (path.StartsWith("/Auth/", StringComparison.OrdinalIgnoreCase))
            return method == "POST" ? DrrApiAuthMode.Company : DrrApiAuthMode.Developer;

        return DrrApiAuthMode.DeveloperUser;
    }

    private static string? GetSchemaRef(JsonElement contentNode)
    {
        if (!contentNode.TryGetProperty("schema", out var schema))
            return null;
        if (schema.TryGetProperty("$ref", out var r))
            return r.GetString();
        if (schema.TryGetProperty("items", out var items) && items.TryGetProperty("$ref", out var ir))
            return ir.GetString();
        return null;
    }

    private static string? GetSchemaType(JsonElement param)
    {
        if (!param.TryGetProperty("schema", out var schema))
            return null;
        if (schema.TryGetProperty("type", out var t))
            return t.GetString();
        if (schema.TryGetProperty("$ref", out var r))
            return r.GetString();
        return null;
    }

    private static string? GetSchemaFormat(JsonElement param)
    {
        if (param.TryGetProperty("schema", out var schema) && schema.TryGetProperty("format", out var f))
            return f.GetString();
        return null;
    }

    private static string? GetSchemaDefault(JsonElement param)
    {
        if (param.TryGetProperty("schema", out var schema) && schema.TryGetProperty("default", out var d))
            return d.ValueKind switch
            {
                JsonValueKind.Null => null,
                JsonValueKind.String => d.GetString(),
                JsonValueKind.Number => d.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null
            };
        return null;
    }

    private static string BuildExampleFromSchema(JsonElement schema, JsonElement allSchemas, int depth)
    {
        if (depth > 4)
            return "null";

        if (schema.TryGetProperty("$ref", out var r))
        {
            var name = r.GetString()?.Split('/').LastOrDefault();
            if (!string.IsNullOrEmpty(name) &&
                allSchemas.TryGetProperty(name, out var resolved))
                return BuildExampleFromSchema(resolved, allSchemas, depth + 1);
        }

        if (schema.TryGetProperty("type", out var typeEl))
        {
            var type = typeEl.GetString();
            if (type == "array" && schema.TryGetProperty("items", out var items))
                return "[\n  " + BuildExampleFromSchema(items, allSchemas, depth + 1) + "\n]";
            if (type == "object")
            {
                if (!schema.TryGetProperty("properties", out var props))
                    return "{}";
                var lines = new List<string>();
                foreach (var p in props.EnumerateObject())
                {
                    var val = BuildExampleFromSchema(p.Value, allSchemas, depth + 1);
                    lines.Add($"  \"{p.Name}\": {val}");
                }
                return "{\n" + string.Join(",\n", lines) + "\n}";
            }
            return type switch
            {
                "string" => schema.TryGetProperty("format", out var fmt) && fmt.GetString() == "date-time"
                    ? "\"2026-01-01T00:00:00Z\""
                    : "\"\"",
                "integer" or "number" => "0",
                "boolean" => "false",
                _ => "null"
            };
        }

        return "{}";
    }
}
