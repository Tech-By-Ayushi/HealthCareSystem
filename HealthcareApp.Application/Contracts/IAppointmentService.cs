using HealthcareApp.Core.Enums;
using HealthcareApp.Shared.DTOs.Appointment;
using HealthcareApp.Shared.DTOs.Auth; // Assuming you'll add UserDto here
using HealthcareApp.Shared.DTOs; // For a generic response DTO

namespace HealthcareApp.Application.Contracts
{
    public interface IAppointmentService
    {
        // --- Patient Actions ---
        Task<GenericResponse> CreateAppointmentAsync(string patientId, CreateAppointmentRequest request);
        Task<GenericResponse> CancelAppointmentAsync(string userId, int appointmentId, bool isAdmin = false);
        Task<List<AppointmentDetailsDto>> GetPatientAppointmentsAsync(string patientId);

        // --- Doctor Actions ---
        Task<List<AppointmentDetailsDto>> GetDoctorAppointmentsAsync(string doctorId);
        Task<GenericResponse> UpdateAppointmentStatusAsync(string doctorId, int appointmentId, AppointmentStatus newStatus);
        Task<List<UserDto>> GetAvailableDoctorsAsync();

        // --- Admin Actions ---
        Task<List<AppointmentDetailsDto>> GetAllAppointmentsAsync();
        Task<GenericResponse> AddPrescriptionAsync(string doctorId, int appointmentId, UpdatePrescriptionRequest request);
        Task<GenericResponse> UpdateAppointmentTimeAsync(string userId, int appointmentId, UpdateAppointmentTimeRequest request);
        Task<AppointmentDetailsDto> GetAppointmentByIdAsync(int appointmentId, string userId, bool isAdmin = false);
    }
}