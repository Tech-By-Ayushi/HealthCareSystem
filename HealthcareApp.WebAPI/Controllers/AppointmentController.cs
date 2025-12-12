using HealthcareApp.Application.Contracts;
using HealthcareApp.Core.Entities;
using HealthcareApp.Core.Enums;
using HealthcareApp.Shared.DTOs;
using HealthcareApp.Shared.DTOs.Appointment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HealthcareApp.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // All endpoints in this controller require a user to be logged in.
    public class AppointmentController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;
        private readonly UserManager<ApplicationUser> _userManager;

        public AppointmentController(IAppointmentService appointmentService, UserManager<ApplicationUser> userManager)
        {
            _appointmentService = appointmentService;
            _userManager = userManager;
        }

        // --- COMMON ---

        [HttpGet("doctors")]
        public async Task<IActionResult> GetAvailableDoctors()
        {
            var doctors = await _appointmentService.GetAvailableDoctorsAsync();
            return Ok(doctors);
        }

        // --- PATIENT ACTIONS ---

        [HttpPost("book")]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> BookAppointment([FromBody] CreateAppointmentRequest request)
        {
            var patientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (patientId == null)
            {
                return Unauthorized();
            }

            var result = await _appointmentService.CreateAppointmentAsync(patientId, request);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpGet("mypatientappointments")]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> GetMyPatientAppointments()
        {
            var patientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (patientId == null)
            {
                return Unauthorized();
            }

            var appointments = await _appointmentService.GetPatientAppointmentsAsync(patientId);
            return Ok(appointments);
        }

        // --- DOCTOR ACTIONS ---

        [HttpGet("mydoctorappointments")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> GetMyDoctorAppointments()
        {
            var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (doctorId == null)
            {
                return Unauthorized();
            }

            var appointments = await _appointmentService.GetDoctorAppointmentsAsync(doctorId);
            return Ok(appointments);
        }

        [HttpPut("{id}/update-status")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (doctorId == null)
            {
                return Unauthorized();
            }

            var result = await _appointmentService.UpdateAppointmentStatusAsync(doctorId, id, request.NewStatus);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }
        // ...

        [HttpPut("{id}/prescription")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> AddPrescription(int id, [FromBody] UpdatePrescriptionRequest request)
        {
            var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (doctorId == null) return Unauthorized();

            var result = await _appointmentService.AddPrescriptionAsync(doctorId, id, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPut("{id}/update-time")]
        [Authorize(Roles = "Patient,Doctor")] // Both can update
        public async Task<IActionResult> UpdateAppointmentTime(int id, [FromBody] UpdateAppointmentTimeRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var result = await _appointmentService.UpdateAppointmentTimeAsync(userId, id, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // ...

        // --- PATIENT & DOCTOR ACTIONS ---

        [HttpPut("{id}/cancel")]
        [Authorize(Roles = "Patient,Doctor,Admin")] // <--- 1. Check this
        public async Task<IActionResult> CancelAppointment(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            // --- 2. ADD THIS CHECK ---
            var isAdmin = User.IsInRole("Admin");

            // --- 3. PASS 'isAdmin' HERE ---
            var result = await _appointmentService.CancelAppointmentAsync(userId, id, isAdmin);

            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        // --- ADMIN ACTIONS ---

        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllAppointments()
        {
            var appointments = await _appointmentService.GetAllAppointmentsAsync();
            return Ok(appointments);
        }
        // ...

        [HttpGet("{id}")]
        [Authorize(Roles = "Doctor,Patient,Admin")]
        public async Task<IActionResult> GetAppointmentDetails(int id)
        {
            // --- DEBUG LOGS ---
            Console.WriteLine($"--- HIT GetAppointmentDetails for ID: {id} ---");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            Console.WriteLine($"User ID: {userId}");

            var isAdmin = User.IsInRole("Admin");
            Console.WriteLine($"Is Admin? {isAdmin}"); // <--- CHECK THIS IN CONSOLE
                                                       // ------------------

            if (userId == null) return Unauthorized();

            var appointment = await _appointmentService.GetAppointmentByIdAsync(id, userId, isAdmin);

            if (appointment == null)
            {
                Console.WriteLine("Appointment was NULL (Not found or filtered out)");
                return NotFound(new GenericResponse { Success = false, Message = "Appointment not found or you do not have permission." });
            }

            Console.WriteLine("Appointment found! Returning 200 OK.");
            return Ok(appointment);
        }


    }
}