using Blazored.LocalStorage;
using HealthcareApp.Client.Auth;
using HealthcareApp.Shared.DTOs;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
namespace HealthcareApp.Client.Http
{
    public class AuthHttpInterceptor : DelegatingHandler
    {
        private readonly ILocalStorageService _localStorage;
        private readonly HttpClient _authRefreshClient;
        private readonly IServiceProvider _serviceProvider;
        // Use IHttpClientFactory to get the named "AuthRefreshClient"
        public AuthHttpInterceptor(ILocalStorageService localStorage,
                                   IHttpClientFactory httpClientFactory,
                                   IServiceProvider serviceProvider)
        {
            _localStorage = localStorage;
            _authRefreshClient = httpClientFactory.CreateClient("AuthRefreshClient");
            _serviceProvider = serviceProvider;         }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // 1. Get the token from storage
            var token = await _localStorage.GetItemAsync<string>("accessToken", cancellationToken);

            // 2. If token exists, attach it to the request header
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            // 3. Send the request
            var response = await base.SendAsync(request, cancellationToken);

            // 4. If response is 401 (Unauthorized), try to refresh the token
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                // Try to refresh
                var newTokens = await RefreshTokenAsync(cancellationToken);

                if (newTokens != null)
                {
                    // 5. Refresh succeeded: save new tokens and retry the original request
                    await _localStorage.SetItemAsync("accessToken", newTokens.AccessToken, cancellationToken);
                    await _localStorage.SetItemAsync("refreshToken", newTokens.RefreshToken, cancellationToken);

                    // Re-set the auth header on the original request
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newTokens.AccessToken);

                    // Notify the app that the user is authenticated (with the new token)
                    // We must cast to our custom provider to access the Notify method
                    // Lazily resolve the AuthProvider to break the cycle
                    var authStateProvider = _serviceProvider.GetRequiredService<AuthenticationStateProvider>();
                    ((ApiAuthenticationStateProvider)authStateProvider).NotifyUserAuthentication(newTokens.AccessToken);
                    // Retry the original request
                    response = await base.SendAsync(request, cancellationToken);
                }
                else
                {
                    // 6. Refresh failed: Log the user out
                    await _localStorage.RemoveItemAsync("accessToken", cancellationToken);
                    await _localStorage.RemoveItemAsync("refreshToken", cancellationToken);
                    // Lazily resolve the AuthProvider
                    var authStateProvider = _serviceProvider.GetRequiredService<AuthenticationStateProvider>();
                    ((ApiAuthenticationStateProvider)authStateProvider).NotifyUserLogout();
                }
            }

            return response;
        }

        private async Task<LoginResponse?> RefreshTokenAsync(CancellationToken cancellationToken)
        {
            try
            {
                // Get old tokens from storage
                var accessToken = await _localStorage.GetItemAsync<string>("accessToken", cancellationToken);
                var refreshToken = await _localStorage.GetItemAsync<string>("refreshToken", cancellationToken);

                if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(refreshToken))
                {
                    return null;
                }

                var request = new RefreshTokenRequest
                {
                    AccessToken = accessToken,
                    RefreshToken = refreshToken
                };

                // Use the special "_authRefreshClient" to make the call
                var httpResponse = await _authRefreshClient.PostAsJsonAsync("api/auth/refresh", request, cancellationToken);

                if (httpResponse.IsSuccessStatusCode)
                {
                    return await httpResponse.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken);
                }
            }
            catch { /* Suppress errors */ }

            return null; // Failed to refresh
        }
    }
}