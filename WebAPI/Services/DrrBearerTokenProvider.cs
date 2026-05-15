using WebAPI.Models.DrrApi;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services;

public sealed class DrrBearerTokenProvider : IDrrBearerTokenProvider
{
    private readonly IAuthSessionStore _sessionStore;

    public DrrBearerTokenProvider(IAuthSessionStore sessionStore)
    {
        _sessionStore = sessionStore;
    }

    public async Task<DrrBearerTokenResult> GetBearerAsync(DrrApiAuthMode mode, CancellationToken cancellationToken = default)
    {
        var snap = await _sessionStore.LoadAsync(cancellationToken).ConfigureAwait(false);

        return mode switch
        {
            DrrApiAuthMode.None => new DrrBearerTokenResult(true, null, null),
            DrrApiAuthMode.Company => Require(snap.CompanyToken, "Falta CompanyToken. Complete el paso 1 en Login API."),
            DrrApiAuthMode.Developer => Require(snap.DeveloperToken, "Falta DeveloperToken. Obtenga TokenDeveloper en Login API."),
            DrrApiAuthMode.DeveloperUser => RequireComposite(snap.DeveloperToken, snap.UserToken),
            DrrApiAuthMode.App => new DrrBearerTokenResult(false, null,
                "Este endpoint usa Bearer de aplicación (TokenApp). No está en el flujo Login estándar; ingrese el token manualmente en el explorador si lo tiene."),
            _ => new DrrBearerTokenResult(false, null, "Modo de autenticación no reconocido.")
        };
    }

    private static DrrBearerTokenResult Require(string? token, string message)
    {
        if (string.IsNullOrWhiteSpace(token))
            return new DrrBearerTokenResult(false, null, message);
        return new DrrBearerTokenResult(true, token.Trim(), null);
    }

    private static DrrBearerTokenResult RequireComposite(string? dev, string? user)
    {
        if (string.IsNullOrWhiteSpace(dev))
            return new DrrBearerTokenResult(false, null, "Falta DeveloperToken.");
        if (string.IsNullOrWhiteSpace(user))
            return new DrrBearerTokenResult(false, null, "Falta UserToken. Complete TokenUser en Login API.");
        return new DrrBearerTokenResult(true, $"{dev.Trim()}.{user.Trim()}", null);
    }
}
