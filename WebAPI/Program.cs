using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Options;
using WebAPI;
using WebAPI.Configuration;
using WebAPI.Services;
using WebAPI.Services.Abstractions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Opciones API DRR (wwwroot/appsettings.json → sección "DrrApi")
builder.Services.Configure<DrrApiOptions>(builder.Configuration.GetSection(DrrApiOptions.SectionName));

// Cliente por defecto: mismo origen (recursos estáticos / futuro host)
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Cliente nombrado hacia Azure (IHttpClientFactory permite BaseAddress distinto sin mezclar responsabilidades)
builder.Services.AddHttpClient("DrrApi", (sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<DrrApiOptions>>().Value;
    var baseUrl = string.IsNullOrWhiteSpace(opts.BaseUrl)
        ? "https://drrsystemas4.azurewebsites.net"
        : opts.BaseUrl.TrimEnd('/');
    client.BaseAddress = new Uri(baseUrl + "/");
});

builder.Services.AddScoped<IActivityLog, ActivityLogService>();
builder.Services.AddScoped<IDrrAuthService, DrrAuthService>();
builder.Services.AddScoped<IAuthSessionStore, AuthCookieSessionStore>();

await builder.Build().RunAsync();
