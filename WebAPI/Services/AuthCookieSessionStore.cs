using Microsoft.JSInterop;
using WebAPI.Models;
using WebAPI.Services.Abstractions;

namespace WebAPI.Services;

/// <summary>
/// Implementación vía <c>drrAuthCookies</c> en wwwroot/js/drrAuthCookies.js.
/// </summary>
public sealed class AuthCookieSessionStore : IAuthSessionStore
{
    public const string KeyCompany = "DrrWeb_company";
    public const string KeyDevToken = "DrrWeb_devTok";
    public const string KeyUserToken = "DrrWeb_userTok";
    public const string KeyDevUserName = "DrrWeb_devUser";
    public const string KeyApiUserName = "DrrWeb_apiUser";
    public const string KeyCompanyDisplayName = "DrrWeb_companyName";

    private readonly IJSRuntime _js;
    private readonly ILogger<AuthCookieSessionStore> _logger;

    public AuthCookieSessionStore(IJSRuntime js, ILogger<AuthCookieSessionStore> logger)
    {
        _js = js;
        _logger = logger;
    }

    public int CookieDays { get; init; } = 7;

    public async Task<LoginSessionSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var company = await GetAsync(KeyCompany, cancellationToken).ConfigureAwait(false);
            var devTok = await GetAsync(KeyDevToken, cancellationToken).ConfigureAwait(false);
            var userTok = await GetAsync(KeyUserToken, cancellationToken).ConfigureAwait(false);
            var devUser = await GetAsync(KeyDevUserName, cancellationToken).ConfigureAwait(false);
            var apiUser = await GetAsync(KeyApiUserName, cancellationToken).ConfigureAwait(false);
            var companyName = await GetAsync(KeyCompanyDisplayName, cancellationToken).ConfigureAwait(false);

            return new LoginSessionSnapshot
            {
                CompanyToken = company,
                DeveloperToken = devTok,
                UserToken = userTok,
                DeveloperUserName = devUser,
                ApiUserName = apiUser,
                CompanyDisplayName = companyName
            };
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "No se pudo leer la sesión desde cookies.");
            return new LoginSessionSnapshot();
        }
    }

    public async Task SaveAsync(LoginSessionSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        try
        {
            await SetOrRemoveAsync(KeyCompany, snapshot.CompanyToken, cancellationToken).ConfigureAwait(false);
            await SetOrRemoveAsync(KeyDevToken, snapshot.DeveloperToken, cancellationToken).ConfigureAwait(false);
            await SetOrRemoveAsync(KeyUserToken, snapshot.UserToken, cancellationToken).ConfigureAwait(false);
            await SetOrRemoveAsync(KeyDevUserName, snapshot.DeveloperUserName, cancellationToken).ConfigureAwait(false);
            await SetOrRemoveAsync(KeyApiUserName, snapshot.ApiUserName, cancellationToken).ConfigureAwait(false);
            await SetOrRemoveAsync(KeyCompanyDisplayName, snapshot.CompanyDisplayName, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "No se pudo guardar la sesión en cookies.");
        }
    }

    public async Task ClearUserSessionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyUserToken).ConfigureAwait(false);
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyApiUserName).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "ClearUserSessionAsync");
        }
    }

    public async Task ClearDeveloperSessionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyCompany).ConfigureAwait(false);
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyCompanyDisplayName).ConfigureAwait(false);
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyDevToken).ConfigureAwait(false);
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyDevUserName).ConfigureAwait(false);
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyUserToken).ConfigureAwait(false);
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, KeyApiUserName).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "ClearDeveloperSessionAsync");
        }
    }

    public Task ClearAllAsync(CancellationToken cancellationToken = default)
        => ClearDeveloperSessionAsync(cancellationToken);

    private async Task<string?> GetAsync(string key, CancellationToken cancellationToken)
    {
        return await _js.InvokeAsync<string?>("drrAuthCookies.get", cancellationToken, key).ConfigureAwait(false);
    }

    private async Task SetOrRemoveAsync(string key, string? value, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(value))
            await _js.InvokeVoidAsync("drrAuthCookies.remove", cancellationToken, key).ConfigureAwait(false);
        else
            await _js.InvokeVoidAsync("drrAuthCookies.set", cancellationToken, key, value, CookieDays).ConfigureAwait(false);
    }
}
