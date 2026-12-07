using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;

namespace WebAdmin.Services;

public sealed class DashboardApiClient : IDisposable
{
    public DashboardApiClient(Uri baseAddress, IHttpMessageHandlerFactory factory,
        UserSession session, NavigationManager navigation)
    {
        // Only the transport is pooled. The outer handler belongs to this circuit.
        var handler = new SessionHandler(baseAddress, session, navigation, () => AccessDenied?.Invoke())
        {
            InnerHandler = factory.CreateHandler("WebAPI")
        };
        Client = new HttpClient(handler) { BaseAddress = baseAddress };
    }

    public HttpClient Client { get; }
    public event Action? AccessDenied;

    public void Dispose() => Client.Dispose();

    private sealed class SessionHandler(Uri baseAddress, UserSession session, NavigationManager navigation,
        Action showAccessDenied) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var isApiOrigin = Uri.Compare(request.RequestUri, baseAddress, UriComponents.SchemeAndServer,
                UriFormat.SafeUnescaped, StringComparison.OrdinalIgnoreCase) == 0;
            var token = session.Token;
            if (isApiOrigin && token is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var response = await base.SendAsync(request, cancellationToken);
            if (isApiOrigin && token == session.Token)
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    session.Logout();
                    var currentPage = navigation.ToBaseRelativePath(navigation.Uri).Split('?', '#')[0];
                    if (currentPage != "login")
                    {
                        navigation.NavigateTo("/login");
                    }
                }
                else if (response.StatusCode == HttpStatusCode.Forbidden)
                {
                    showAccessDenied();
                }
            }

            return response;
        }
    }
}
