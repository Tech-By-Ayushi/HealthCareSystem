using Blazored.LocalStorage;
using HealthcareApp.Client;
using HealthcareApp.Client.Auth;
using HealthcareApp.Client.Http; // <-- Add this
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// --- Add our custom HttpInterceptor ---
// 1. Register the interceptor as a DelegatingHandler
builder.Services.AddTransient<AuthHttpInterceptor>();

// 2. Configure the default HttpClient to use the interceptor
builder.Services.AddHttpClient("Api", client =>
{
    // Use the HTTPS URL of your API
    client.BaseAddress = new Uri("https://localhost:7052/");
})
.AddHttpMessageHandler<AuthHttpInterceptor>(); // <-- This line chains the interceptor

// 3. Create a separate, basic HttpClient for *only* the refresh token call
// This avoids a circular dependency loop in the interceptor
builder.Services.AddHttpClient("AuthRefreshClient", client =>
{
    client.BaseAddress = new Uri("https://localhost:7052/");
});

// 4. Make the "Api" HttpClient available for injection
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("Api"));

// --- Add Blazor Services ---
builder.Services.AddMudServices();
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddAuthorizationCore(); // Core auth services

// --- Add our Custom Auth State Provider ---
// This tells Blazor to use our class for managing auth state
builder.Services.AddScoped<AuthenticationStateProvider, ApiAuthenticationStateProvider>();

await builder.Build().RunAsync();