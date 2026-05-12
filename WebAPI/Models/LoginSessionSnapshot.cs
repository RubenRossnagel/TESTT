namespace WebAPI.Models;

/// <summary>
/// Estado de login recuperado desde cookies (sin contraseñas).
/// </summary>
public sealed class LoginSessionSnapshot
{
    public string? CompanyToken { get; set; }
    public string? DeveloperToken { get; set; }
    public string? UserToken { get; set; }
    public string? DeveloperUserName { get; set; }
    public string? ApiUserName { get; set; }

    public bool HasDeveloperSession => !string.IsNullOrEmpty(DeveloperToken);
    public bool HasUserSession => !string.IsNullOrEmpty(UserToken);
}
