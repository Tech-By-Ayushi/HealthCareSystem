using System.ComponentModel.DataAnnotations;

namespace HealthcareApp.Shared.DTOs.Appointment
{
    // DTO for patient or doctor to update time
    public class UpdateAppointmentTimeRequest
    {
        [Required]
        [FutureDate(ErrorMessage = "Appointment must be in the future.")]
        public DateTime NewAppointmentDateTime { get; set; }
    }
}