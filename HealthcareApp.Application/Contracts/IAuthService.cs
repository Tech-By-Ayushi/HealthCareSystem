using HealthcareApp.Shared.DTOs;

namespace HealthcareApp.Application.Contracts
{
    public interface IAuthService
    {
        Task<LoginResponse> RegisterAsync(RegisterRequest model);
        Task<LoginResponse> LoginAsync(LoginRequest model);
        Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest model);
        Task<LoginResponse> RegisterDoctorAsync(RegisterRequest model);
    }
}