using HealthcareApp.Application.Contracts;
using HealthcareApp.Core.Entities;
using HealthcareApp.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace HealthcareApp.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;

        public AuthService(UserManager<ApplicationUser> userManager, IJwtTokenGenerator jwtTokenGenerator)
        {
            _userManager = userManager;
            _jwtTokenGenerator = jwtTokenGenerator;
        }

        public async Task<LoginResponse> LoginAsync(LoginRequest model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            
            if (user == null || !await _userManager.CheckPasswordAsync(user, model.Password))
            {
                return new LoginResponse { Success = false, Message = "Invalid email or password." };
            }

            // Get roles for the user
            var roles = await _userManager.GetRolesAsync(user);

            // Create claims
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id), // User ID
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // Unique token ID
            };
            if (!string.IsNullOrEmpty(user.UserName))
            {
                claims.Add(new Claim(ClaimTypes.Name, user.UserName));
            }
            // Add roles to claims
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // Generate tokens
            var accessToken = _jwtTokenGenerator.GenerateAccessToken(claims);
            var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();

            // Save refresh token to user
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7); // Your 7-day requirement
            await _userManager.UpdateAsync(user);

            return new LoginResponse
            {
                Success = true,
                Message = "Login successful.",
                AccessToken = accessToken,
                RefreshToken = refreshToken
            };
        }

        public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest model)
        {
            // Get principal from expired token
            var principal = _jwtTokenGenerator.GetPrincipalFromExpiredToken(model.AccessToken);
            if (principal == null)
            {
                return new LoginResponse { Success = false, Message = "Invalid access token." };
            }

            // Get user ID from claims
            var userId = principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                return new LoginResponse { Success = false, Message = "Invalid access token payload." };
            }

            // Find user
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || user.RefreshToken != model.RefreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            {
                return new LoginResponse { Success = false, Message = "Invalid refresh token or token expired." };
            }

            // Generate new tokens
            var newAccessToken = _jwtTokenGenerator.GenerateAccessToken(principal.Claims); // Re-use existing claims
            var newRefreshToken = _jwtTokenGenerator.GenerateRefreshToken();

            // Update user with new refresh token
            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            await _userManager.UpdateAsync(user);

            return new LoginResponse
            {
                Success = true,
                Message = "Token refreshed successfully.",
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken
            };
        }

        public async Task<LoginResponse> RegisterAsync(RegisterRequest model)
        {
            if (model.Password != model.ConfirmPassword)
            {
                return new LoginResponse { Success = false, Message = "Passwords do not match." };
            }

            var user = new ApplicationUser
            {
                UserName = model.UserName,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return new LoginResponse { Success = false, Message = $"Registration failed: {errors}" };
            }

            // *** By default, assign 'Patient' role on registration ***
            await _userManager.AddToRoleAsync(user, "Patient");

            // Automatically log in the user after registration
            return await LoginAsync(new LoginRequest { Email = model.Email, Password = model.Password });
        }
        // ... after RegisterAsync method ...

        public async Task<LoginResponse> RegisterDoctorAsync(RegisterRequest model)
        {
            if (model.Password != model.ConfirmPassword)
            {
                return new LoginResponse { Success = false, Message = "Passwords do not match." };
            }

            var user = new ApplicationUser
            {
                UserName = model.UserName,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return new LoginResponse { Success = false, Message = $"Registration failed: {errors}" };
            }

            // *** Assign 'Doctor' role ***
            await _userManager.AddToRoleAsync(user, "Doctor");

            // NOTE: We don't log in the user here, just create the account.
            // We return a simple success message.
            return new LoginResponse
            {
                Success = true,
                Message = $"Doctor account for {user.Email} created successfully."
            };
        }
    }
}