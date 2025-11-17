namespace HealthcareApp.Shared.DTOs.Auth
{
    // A simple DTO to represent a user (like a doctor)
    public class UserDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}