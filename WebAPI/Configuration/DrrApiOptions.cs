namespace WebAPI.Configuration;

/// <summary>
/// Opciones de la API DRR enlazadas desde appsettings.json (sección "DrrApi").
/// </summary>
public sealed class DrrApiOptions
{
    public const string SectionName = "DrrApi";

    /// <summary>URL base sin barra final; ej. https://drrsystemas4.azurewebsites.net</summary>
    public string BaseUrl { get; set; } = "https://drrsystemas4.azurewebsites.net";
}
