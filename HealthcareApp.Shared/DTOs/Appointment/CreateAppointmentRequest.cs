using System.ComponentModel.DataAnnotations;

namespace HealthcareApp.Shared.DTOs.Appointment
{
    // This is what the patient will send to book
    public class CreateAppointmentRequest
    {
        [Required]
        public string DoctorId { get; set; } = string.Empty;

        [Required]
        [FutureDate(ErrorMessage = "Appointment must be in the future.")]
        public DateTime AppointmentDateTime { get; set; }

        public string? Notes { get; set; }
    }

    // --- Helper for validation ---
    public class FutureDateAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value is DateTime dateTime)
            {
                return dateTime > DateTime.Now;
            }
            return false;
        }
    }
}