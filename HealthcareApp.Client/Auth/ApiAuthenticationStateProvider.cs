using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
namespace HealthcareApp.Client.Auth
{
    public class ApiAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly ILocalStorageService _localStorage;
        private readonly HttpClient _httpClient;

        // This holds the user's claims. It's anonymous by default.
        private ClaimsPrincipal _anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        public ApiAuthenticationStateProvider(ILocalStorageService localStorage, HttpClient httpClient)
        {
            _localStorage = localStorage;
            _httpClient = httpClient;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                // 1. Get the access token from local storage
                var accessToken = await _localStorage.GetItemAsync<string>("accessToken");

                if (string.IsNullOrWhiteSpace(accessToken))
                {
                    // No token, user is anonymous
                    return new AuthenticationState(_anonymous);
                }

                // 2. Set the default auth header for all HTTP requests
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                // 3. Parse the token and create a ClaimsPrincipal
                var user = new ClaimsPrincipal(new ClaimsIdentity(ParseClaimsFromJwt(accessToken), "jwtAuth"));

                // 4. Return the user's authentication state
                return new AuthenticationState(user);
            }
            catch
            {
                // Error parsing token, user is anonymous
                return new AuthenticationState(_anonymous);
            }
        }

        // This method is called by our code when the user logs in or out
        public void NotifyUserAuthentication(string token)
        {
            var authenticatedUser = new ClaimsPrincipal(new ClaimsIdentity(ParseClaimsFromJwt(token), "jwtAuth"));
            var authState = Task.FromResult(new AuthenticationState(authenticatedUser));
            NotifyAuthenticationStateChanged(authState);
        }

        // This method is called when the user logs out
        public void NotifyUserLogout()
        {
            var authState = Task.FromResult(new AuthenticationState(_anonymous));
            _httpClient.DefaultRequestHeaders.Authorization = null; // Clear auth header
            NotifyAuthenticationStateChanged(authState);
        }

        // This is a helper to parse the JWT
        private IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
        {
            var claims = new List<Claim>();
            var payload = jwt.Split('.')[1]; // Get the payload part of the token
            var jsonBytes = ParseBase64WithoutPadding(payload);
            var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes);

            if (keyValuePairs != null)
            {
                // Extract common claims
                if (keyValuePairs.TryGetValue(ClaimTypes.Role, out object? roles))
                {
                    if (roles is JsonElement { ValueKind: JsonValueKind.Array } rolesArray)
                    {
                        foreach (var role in rolesArray.EnumerateArray())
                        {
                            claims.Add(new Claim(ClaimTypes.Role, role.ToString()));
                        }
                    }
                    else
                    {
                        claims.Add(new Claim(ClaimTypes.Role, roles.ToString() ?? ""));
                    }
                }

                if (keyValuePairs.TryGetValue(JwtRegisteredClaimNames.Email, out object? email))
                {
                    claims.Add(new Claim(ClaimTypes.Email, email.ToString() ?? ""));
                }

                if (keyValuePairs.TryGetValue(ClaimTypes.Name, out object? name))
                {
                    claims.Add(new Claim(ClaimTypes.Name, name.ToString() ?? ""));
                }

                // --- FIX FOR USER ID (SUB) ---
                // The token has "sub", add it as ClaimTypes.NameIdentifier
                if (keyValuePairs.TryGetValue(JwtRegisteredClaimNames.Sub, out object? sub))
                {
                    claims.Add(new Claim(ClaimTypes.NameIdentifier, sub.ToString() ?? ""));
                }
            }
            return claims;
        }

        private byte[] ParseBase64WithoutPadding(string base64)
        {
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
            }
            return Convert.FromBase64String(base64);
        }
    }
}