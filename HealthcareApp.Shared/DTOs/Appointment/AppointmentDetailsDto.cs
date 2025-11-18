using System.ComponentModel.DataAnnotations;

namespace HealthcareApp.Shared.DTOs.Appointment
{
    // We'll use this to display appointment info
    public class AppointmentDetailsDto
    {
        public int Id { get; set; }
        public DateTime AppointmentDateTime { get; set; }

        public string PatientId { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;

        public string DoctorId { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;

        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Diagnosis { get; set; }
        public string? Prescription { get; set; }
    }
}