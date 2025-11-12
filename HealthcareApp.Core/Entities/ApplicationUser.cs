using Microsoft.AspNetCore.Identity;

namespace HealthcareApp.Core.Entities
{
    public class ApplicationUser : IdentityUser
    {
        // You can add other properties like FirstName, LastName, etc.

        public string? RefreshToken { get; set; }
        public DateTime RefreshTokenExpiryTime { get; set; }
    }
}