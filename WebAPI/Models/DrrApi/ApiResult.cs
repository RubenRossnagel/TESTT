namespace WebAPI.Models.DrrApi;

/// <summary>Resultado de operación de dominio (equivalente a Resultado&lt;T&gt; de AlmaWebApi).</summary>
public sealed class ApiResult<T>
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public T? Data { get; init; }
    public DrrApiOperationResult? Raw { get; init; }

    public static ApiResult<T> Ok(T data, DrrApiOperationResult? raw = null) =>
        new() { Success = true, Data = data, Raw = raw };

    public static ApiResult<T> Fail(string message, DrrApiOperationResult? raw = null) =>
        new() { Success = false, ErrorMessage = message, Raw = raw };
}
