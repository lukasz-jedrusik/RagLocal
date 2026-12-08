using System.Net.Http.Headers;

namespace Rag.Blazor.Services;

public class AuthenticatedHttpClient
{
    private readonly HttpClient _httpClient;

    public AuthenticatedHttpClient(AuthService authService)
    {
        _httpClient = new HttpClient(new BearerTokenHandler(authService) { InnerHandler = new HttpClientHandler() });
    }

    public HttpClient HttpClient => _httpClient;
}

// Token pobierany dla każdego żądania, bo dla Keycloak może wymagać odświeżenia
internal sealed class BearerTokenHandler(AuthService authService) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await authService.GetTokenAsync();
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
