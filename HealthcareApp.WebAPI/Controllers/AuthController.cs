using HealthcareApp.Application.Contracts;
using HealthcareApp.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareApp.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest model)
        {
            var response = await _authService.RegisterAsync(model);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }
        // ... after Register method ...

        [HttpPost("register-doctor")]
        [Authorize(Roles = "Admin")] // <-- This makes it a "secret" API
        public async Task<IActionResult> RegisterDoctor([FromBody] RegisterRequest model)
        {
            var response = await _authService.RegisterDoctorAsync(model);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest model)
        {
            var response = await _authService.LoginAsync(model);
            if (!response.Success)
            {
                return BadRequest(response); // Use 400 for bad credentials
            }
            return Ok(response);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest model)
        {
            var response = await _authService.RefreshTokenAsync(model);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }
    }
}