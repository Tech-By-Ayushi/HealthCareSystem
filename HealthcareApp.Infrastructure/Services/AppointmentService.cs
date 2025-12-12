using HealthcareApp.Application.Contracts;
using HealthcareApp.Core.Entities;
using HealthcareApp.Core.Enums;
using HealthcareApp.Infrastructure.Data;
using HealthcareApp.Shared.DTOs;
using HealthcareApp.Shared.DTOs.Appointment;
using HealthcareApp.Shared.DTOs.Auth;
using Microsoft.AspNetCore.Identity;

using Microsoft.EntityFrameworkCore;
namespace HealthcareApp.Infrastructure.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAppointmentNotifier _notifier;
        public AppointmentService(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IAppointmentNotifier notifier)
        {
            _context = context;
            _userManager = userManager;
            _notifier = notifier;
        }

        // --- Patient: Create ---
        public async Task<GenericResponse> CreateAppointmentAsync(string patientId, CreateAppointmentRequest request)
        {
            var patient = await _userManager.FindByIdAsync(patientId);
            var doctor = await _userManager.FindByIdAsync(request.DoctorId);
            if (patient == null || doctor == null)
            {
                return new GenericResponse { Success = false, Message = "Patient or Doctor not found." };
            }

            var appointmentTime = request.AppointmentDateTime.ToUniversalTime();

            // Define a small window (e.g., check if an appointment exists within +/- 1 minute)
            // This solves the SQL precision issue.
            var minTime = appointmentTime.AddMinutes(-1);
            var maxTime = appointmentTime.AddMinutes(1);

            // --- CHECK 1: Did YOU already book this? ---
            var selfBooking = await _context.Appointments
                .AnyAsync(a => a.PatientId == patientId &&
                               a.DoctorId == request.DoctorId &&
                               a.AppointmentDateTime > minTime && a.AppointmentDateTime < maxTime && // Loose Time Check
                               a.Status != AppointmentStatus.CancelledByDoctor &&
                               a.Status != AppointmentStatus.CancelledByPatient);

            if (selfBooking)
            {
                return new GenericResponse { Success = false, Message = "You have already booked an appointment with this doctor at this time." };
            }

            // --- CHECK 2: Is the doctor busy with ANYONE? ---
            var doctorBusy = await _context.Appointments
                .AnyAsync(a => a.DoctorId == request.DoctorId &&
                               a.AppointmentDateTime > minTime && a.AppointmentDateTime < maxTime && // Loose Time Check
                               a.Status != AppointmentStatus.CancelledByDoctor &&
                               a.Status != AppointmentStatus.CancelledByPatient);

            if (doctorBusy)
            {
                return new GenericResponse { Success = false, Message = "Doctor is unavailable at this time." };
            }

            var appointment = new Appointment
            {
                PatientId = patientId,
                DoctorId = request.DoctorId,
                AppointmentDateTime = appointmentTime,
                Notes = request.Notes,
                Status = AppointmentStatus.Pending
            };

            await _context.Appointments.AddAsync(appointment);
            await _context.SaveChangesAsync();
            await _notifier.SendAppointmentUpdateAsync();

            return new GenericResponse { Success = true, Message = "Appointment booked successfully." };
        }

        // --- Patient/Doctor: Cancel ---
        public async Task<GenericResponse> CancelAppointmentAsync(string userId, int appointmentId, bool isAdmin = false)
        {
            var appointment = await _context.Appointments.FindAsync(appointmentId);
            if (appointment == null)
            {
                return new GenericResponse { Success = false, Message = "Appointment not found." };
            }

            // Allow if user is Patient, Doctor, OR Admin
            if (appointment.PatientId == userId)
            {
                appointment.Status = AppointmentStatus.CancelledByPatient;
            }
            else if (appointment.DoctorId == userId)
            {
                appointment.Status = AppointmentStatus.CancelledByDoctor;
            }
            else if (isAdmin) // <--- NEW CHECK
            {
                appointment.Status = AppointmentStatus.CancelledByAdmin; // Admins cancel on behalf of the system/doctor
            }
            else
            {
                return new GenericResponse { Success = false, Message = "Unauthorized." };
            }

            await _context.SaveChangesAsync();
            await _notifier.SendAppointmentUpdateAsync();

            return new GenericResponse { Success = true, Message = "Appointment cancelled." };
        }

        // --- Patient: View ---
        public async Task<List<AppointmentDetailsDto>> GetPatientAppointmentsAsync(string patientId)
        {
            return await _context.Appointments
                .Where(a => a.PatientId == patientId)
                .Include(a => a.Doctor) // Get doctor details
                .Include(a => a.Patient)
                .Select(a => new AppointmentDetailsDto
                {
                    Id = a.Id,
                    AppointmentDateTime = a.AppointmentDateTime,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor.UserName ?? "N/A",
                    PatientId = a.PatientId,
                    PatientName = a.Patient.UserName ?? "N/A", // We can include this, but it's redundant here
                    Notes = a.Notes,
                    Status = a.Status.ToString()
                })
                .OrderBy(a => a.AppointmentDateTime)
                .ToListAsync();
        }

        // --- Doctor: View ---
        public async Task<List<AppointmentDetailsDto>> GetDoctorAppointmentsAsync(string doctorId)
        {
            return await _context.Appointments
                .Where(a => a.DoctorId == doctorId)
                .Include(a => a.Patient) // Get patient details
                .Select(a => new AppointmentDetailsDto
                {
                    Id = a.Id,
                    AppointmentDateTime = a.AppointmentDateTime,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor.UserName ?? "N/A", // Redundant here
                    PatientId = a.PatientId,
                    PatientName = a.Patient.UserName ?? "N/A",
                    Notes = a.Notes,
                    Status = a.Status.ToString()
                })
                .OrderBy(a => a.AppointmentDateTime)
                .ToListAsync();
        }

        // --- Doctor: Update Status ---
        public async Task<GenericResponse> UpdateAppointmentStatusAsync(string doctorId, int appointmentId, AppointmentStatus newStatus)
        {
            var appointment = await _context.Appointments.FindAsync(appointmentId);
            if (appointment == null)
            {
                return new GenericResponse { Success = false, Message = "Appointment not found." };
            }

            if (appointment.DoctorId != doctorId)
            {
                return new GenericResponse { Success = false, Message = "Unauthorized." };
            }

            // Add any business logic here (e.g., can't confirm a cancelled appt)
            appointment.Status = newStatus;
            await _context.SaveChangesAsync();
            await _notifier.SendAppointmentUpdateAsync();
            return new GenericResponse { Success = true, Message = $"Appointment status updated to {newStatus}." };
        }

        // --- Get All Doctors (for booking) ---
        public async Task<List<UserDto>> GetAvailableDoctorsAsync()
        {
            var doctors = await _userManager.GetUsersInRoleAsync("Doctor");
            return doctors.Select(d => new UserDto
            {
                Id = d.Id,
                UserName = d.UserName ?? "N/A",
                Email = d.Email ?? "N/A"
            }).ToList();
        }

        // --- Admin: View All ---
        public async Task<List<AppointmentDetailsDto>> GetAllAppointmentsAsync()
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Select(a => new AppointmentDetailsDto
                {
                    Id = a.Id,
                    AppointmentDateTime = a.AppointmentDateTime,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor.UserName ?? "N/A",
                    PatientId = a.PatientId,
                    PatientName = a.Patient.UserName ?? "N/A",
                    Notes = a.Notes,
                    Status = a.Status.ToString()
                })
                .OrderByDescending(a => a.AppointmentDateTime)
                .ToListAsync();
        }
        // Add this at the end of the class

        public async Task<GenericResponse> AddPrescriptionAsync(string doctorId, int appointmentId, UpdatePrescriptionRequest request)
        {
            var appointment = await _context.Appointments.FindAsync(appointmentId);
            if (appointment == null)
            {
                return new GenericResponse { Success = false, Message = "Appointment not found." };
            }

            // Security Check: Is this your patient?
            if (appointment.DoctorId != doctorId)
            {
                return new GenericResponse { Success = false, Message = "Unauthorized." };
            }

            // Business Rule: Can only add prescription to confirmed or completed appointments
            if (appointment.Status != AppointmentStatus.Confirmed && appointment.Status != AppointmentStatus.Completed)
            {
                return new GenericResponse { Success = false, Message = "Can only add prescriptions to confirmed or completed appointments." };
            }

            appointment.Diagnosis = request.Diagnosis;
            appointment.Prescription = request.Prescription;

            await _context.SaveChangesAsync();
            await _notifier.SendAppointmentUpdateAsync(); // Notify patient

            return new GenericResponse { Success = true, Message = "Prescription added successfully." };
        }

        public async Task<GenericResponse> UpdateAppointmentTimeAsync(string userId, int appointmentId, UpdateAppointmentTimeRequest request)
        {
            var appointment = await _context.Appointments.FindAsync(appointmentId);
            if (appointment == null)
            {
                return new GenericResponse { Success = false, Message = "Appointment not found." };
            }

            // Security Check: Is this your appointment?
            if (appointment.PatientId != userId && appointment.DoctorId != userId)
            {
                return new GenericResponse { Success = false, Message = "Unauthorized." };
            }

            // Business Rule: Can only update time for pending or confirmed appointments
            if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Confirmed)
            {
                return new GenericResponse { Success = false, Message = "Cannot reschedule a cancelled or completed appointment." };
            }

            // --- CONFLICT CHECK (Your Requirement) ---
            var doctorId = appointment.DoctorId;
            var newTime = request.NewAppointmentDateTime.ToUniversalTime();

            var conflictingAppointment = await _context.Appointments
                .AnyAsync(a => a.DoctorId == doctorId &&
                               a.AppointmentDateTime == newTime &&
                               a.Id != appointmentId && // Don't conflict with itself
                               (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed));

            if (conflictingAppointment)
            {
                return new GenericResponse { Success = false, Message = "Doctor is unavailable at this new time." };
            }

            appointment.AppointmentDateTime = newTime;

            await _context.SaveChangesAsync();
            await _notifier.SendAppointmentUpdateAsync(); // Notify other party

            return new GenericResponse { Success = true, Message = "Appointment rescheduled successfully." };
        }

        public async Task<AppointmentDetailsDto> GetAppointmentByIdAsync(int appointmentId, string userId, bool isAdmin = false)
        {
            var query = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .AsQueryable();

            // --- THIS IS THE FIX ---
            // Only filter by User ID if they are NOT an Admin
            if (!isAdmin)
            {
                query = query.Where(a => a.PatientId == userId || a.DoctorId == userId);
            }
            // -----------------------

            var appointment = await query
                .Where(a => a.Id == appointmentId)
                .Select(a => new AppointmentDetailsDto
                {
                    Id = a.Id,
                    AppointmentDateTime = a.AppointmentDateTime,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor.UserName ?? "N/A",
                    PatientId = a.PatientId,
                    PatientName = a.Patient.UserName ?? "N/A",
                    Notes = a.Notes,
                    Status = a.Status.ToString(),
                    Diagnosis = a.Diagnosis,
                    Prescription = a.Prescription
                })
                .FirstOrDefaultAsync();

            return appointment;
        }
    }
}