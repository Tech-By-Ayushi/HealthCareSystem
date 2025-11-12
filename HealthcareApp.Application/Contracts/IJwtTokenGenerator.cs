using System.Security.Claims;

namespace HealthcareApp.Application.Contracts
{
    public interface IJwtTokenGenerator
    {
        string GenerateAccessToken(IEnumerable<Claim> claims);
        string GenerateRefreshToken();
        ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    }
}