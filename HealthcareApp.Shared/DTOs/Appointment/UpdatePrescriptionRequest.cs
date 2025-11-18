using System.ComponentModel.DataAnnotations;

namespace HealthcareApp.Shared.DTOs.Appointment
{
    // DTO for the doctor to add diagnosis/prescription
    public class UpdatePrescriptionRequest
    {
        [Required]
        public string Diagnosis { get; set; } = string.Empty;

        [Required]
        public string Prescription { get; set; } = string.Empty;
    }
}