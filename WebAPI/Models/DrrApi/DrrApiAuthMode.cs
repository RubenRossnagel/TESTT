namespace WebAPI.Models.DrrApi;

/// <summary>Modo de autenticación Bearer según documentación Swagger de la API DRR.</summary>
public enum DrrApiAuthMode
{
    /// <summary>Sin header Authorization.</summary>
    None,

    /// <summary>Bearer = CompanyToken (DRR). Ej.: POST Auth/TokenDeveloper.</summary>
    Company,

    /// <summary>Bearer = DeveloperToken. Ej.: POST Auth/TokenUser, GET Log/LogData.</summary>
    Developer,

    /// <summary>Bearer = DeveloperToken.UserToken (mayoría de endpoints de negocio).</summary>
    DeveloperUser,

    /// <summary>Bearer de aplicación (GrupoDeCompra, etc.). Requiere token distinto al flujo login estándar.</summary>
    App
}
