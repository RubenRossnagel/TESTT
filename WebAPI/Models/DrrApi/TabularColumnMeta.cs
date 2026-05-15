namespace WebAPI.Models.DrrApi;

/// <summary>Metadatos de columna (visibilidad por defecto, tipo).</summary>
public sealed class TabularColumnMeta
{
    public required string Name { get; init; }
    /// <summary>true = array/objeto JSON; oculta por defecto si además es muy ancha.</summary>
    public bool IsComplex { get; init; }
    public bool DefaultVisible { get; init; } = true;
}
