namespace WebAPI.Services;

/// <summary>Nombre de empresa activa (sesión) compartido entre página principal y modales.</summary>
public sealed class ActiveCompanyState
{
    public string? DisplayName { get; private set; }

    public event Action? Changed;

    public void SetDisplayName(string? name)
    {
        var trimmed = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        if (string.Equals(DisplayName, trimmed, StringComparison.Ordinal))
            return;

        DisplayName = trimmed;
        Changed?.Invoke();
    }
}
