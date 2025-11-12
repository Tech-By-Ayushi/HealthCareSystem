using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareApp.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // This entire controller requires the user to be logged in.
    public class DataController : ControllerBase
    {
        [HttpGet("for-patients")]
        [Authorize(Roles = "Patient")]
        public IActionResult GetPatientData()
        {
            // In a real app, you'd query the database for patient-specific info
            return Ok(new { Message = $"This is secret data for PATIENTS only. Welcome {User.Identity.Name}!" });
        }

        [HttpGet("for-doctors")]
        [Authorize(Roles = "Doctor")]
        public IActionResult GetDoctorData()
        {
            // In a real app, you'd get doctor-specific data
            return Ok(new { Message = "This is protected information for DOCTORS." });
        }

        [HttpGet("for-admins")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetAdminData()
        {
            return Ok(new { Message = "This is top-secret data for ADMINS." });
        }
    }
}