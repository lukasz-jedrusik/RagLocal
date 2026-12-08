using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.JSInterop;
using Rag.Blazor.Models;

namespace Rag.Blazor.Services;

public class AuthService
{
    private readonly IJSRuntime _jsRuntime;
    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private readonly IAccessTokenProvider _accessTokenProvider;
    private readonly NavigationManager _navigationManager;
    private UserInfo? _currentUser;

    public event Action? OnAuthStateChanged;

    public AuthService(
        IJSRuntime jsRuntime,
        AuthenticationStateProvider authenticationStateProvider,
        IAccessTokenProvider accessTokenProvider,
        NavigationManager navigationManager)
    {
        _jsRuntime = jsRuntime;
        _authenticationStateProvider = authenticationStateProvider;
        _accessTokenProvider = accessTokenProvider;
        _navigationManager = navigationManager;
    }

    public UserInfo? CurrentUser => _currentUser;

    public bool IsAuthenticated =>
        _currentUser != null &&
        (_currentUser.Provider == AuthProvider.Keycloak || !string.IsNullOrEmpty(_currentUser.IdToken));

    public async Task<string?> GetTokenAsync()
    {
        if (_currentUser == null)
        {
            return null;
        }

        if (_currentUser.Provider == AuthProvider.Google)
        {
            return _currentUser.IdToken;
        }

        var result = await _accessTokenProvider.RequestAccessToken();
        if (result.TryGetToken(out var token))
        {
            return token.Value;
        }

        // Sesja Keycloak wygasła – wymagane ponowne logowanie
        _navigationManager.NavigateToLogin("authentication/login");
        return null;
    }

    public async Task InitializeAsync()
    {
        try
        {
            // Sprawdź czy użytkownik jest już zalogowany (token w sessionStorage)
            var userJson = await _jsRuntime.InvokeAsync<string?>("sessionStorage.getItem", "user");
            if (!string.IsNullOrEmpty(userJson))
            {
                _currentUser = JsonSerializer.Deserialize<UserInfo>(userJson);
                NotifyAuthStateChanged();
                return;
            }

            // Po powrocie z logowania Keycloak (OIDC) stan jest przechowywany przez bibliotekę
            var authState = await _authenticationStateProvider.GetAuthenticationStateAsync();
            var identity = authState.User.Identity;
            if (identity?.IsAuthenticated == true)
            {
                _currentUser = new UserInfo
                {
                    Provider = AuthProvider.Keycloak,
                    Name = authState.User.FindFirst("name")?.Value ?? identity.Name ?? string.Empty,
                    Email = authState.User.FindFirst("email")?.Value ?? string.Empty
                };
                NotifyAuthStateChanged();
            }
        }
        catch
        {
            // Ignore errors during initialization
        }
    }

    public async Task SignInAsync(UserInfo userInfo)
    {
        _currentUser = userInfo;

        // Zapisz token w sessionStorage
        var userJson = JsonSerializer.Serialize(userInfo);
        await _jsRuntime.InvokeVoidAsync("sessionStorage.setItem", "user", userJson);

        NotifyAuthStateChanged();
    }

    public async Task SignInWithKeycloakAsync()
    {
        // Wyczyść ewentualną sesję Google, aby po powrocie nie została użyta
        await _jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", "user");
        _navigationManager.NavigateToLogin("authentication/login");
    }

    public async Task SignOutAsync()
    {
        var provider = _currentUser?.Provider;
        _currentUser = null;

        // Usuń token z sessionStorage
        await _jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", "user");

        NotifyAuthStateChanged();

        if (provider == AuthProvider.Keycloak)
        {
            _navigationManager.NavigateToLogout("authentication/logout");
            return;
        }

        await _jsRuntime.InvokeVoidAsync("googleSignOut");
    }

    private void NotifyAuthStateChanged()
    {
        OnAuthStateChanged?.Invoke();
    }
}
