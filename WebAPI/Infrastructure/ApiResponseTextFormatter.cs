using System.Text;
using System.Text.Json;
using WebAPI.Models.DrrApi;
using WebAPI.Services.Abstractions;

namespace WebAPI.Infrastructure;

/// <summary>Formateo de respuestas HTTP para vista previa y portapapeles.</summary>
public static class ApiResponseTextFormatter
{
    public static string FormatDump(DrrApiOperationResult r) => FormatDump(
        r.HttpStatus, r.ResponseReasonPhrase, r.ResponseContentType, r.FullResponseBody);

    public static string FormatDump(AuthOperationResult r) => FormatDump(
        r.HttpStatus, r.ResponseReasonPhrase, r.ResponseContentType, r.FullResponseBody);

    public static string FormatDump(int? httpStatus, string? reasonPhrase, string? contentType, string? body)
    {
        var sb = new StringBuilder();
        if (httpStatus is int code)
        {
            sb.Append("HTTP ").Append(code);
            if (!string.IsNullOrEmpty(reasonPhrase))
                sb.Append(' ').Append(reasonPhrase);
            sb.AppendLine();
        }
        sb.Append("Content-Type: ").Append(contentType ?? "(desconocido)").AppendLine();
        sb.AppendLine();
        sb.Append(body ?? "");
        return sb.ToString();
    }

    public static DrrApiOperationResult ToDrrApiResult(AuthOperationResult r) =>
        new(r.Ok, r.UserMessage, r.HttpStatus, r.ResponseReasonPhrase, r.ResponseContentType, r.ResponseSnippet, r.FullResponseBody);

    public static string GetDisplayBody(DrrApiOperationResult? r) =>
        string.IsNullOrWhiteSpace(r?.FullResponseBody) ? (r?.ResponseSnippet ?? "") : r!.FullResponseBody!;

    public static string PrettifyBody(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return "";
        try
        {
            using var doc = JsonDocument.Parse(body);
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (JsonException)
        {
            return body;
        }
    }
}
