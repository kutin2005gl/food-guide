using Microsoft.AspNetCore.Components;
using WebAdmin.Services;

var builder = WebApplication.CreateBuilder(args);

if (!Uri.TryCreate(builder.Configuration["Api:BaseUrl"], UriKind.Absolute, out var apiBaseUrl) ||
    (apiBaseUrl.Scheme != Uri.UriSchemeHttp && apiBaseUrl.Scheme != Uri.UriSchemeHttps))
{
    throw new InvalidOperationException("Api:BaseUrl phải là một URL HTTP hoặc HTTPS tuyệt đối.");
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddScoped<UserSession>();

// Kết nối tới WebAPI
builder.Services.AddHttpClient("WebAPI").RedactLoggedHeaders(["Authorization"]);
builder.Services.AddScoped(services => new DashboardApiClient(
    apiBaseUrl,
    services.GetRequiredService<IHttpMessageHandlerFactory>(),
    services.GetRequiredService<UserSession>(),
    services.GetRequiredService<NavigationManager>()));

var app = builder.Build();

app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<WebAdmin.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();
