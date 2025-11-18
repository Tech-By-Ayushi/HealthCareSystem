using HealthcareApp.Core.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthcareApp.Core.Entities
{
    public class Appointment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public DateTime AppointmentDateTime { get; set; }

        [Required]
        public string PatientId { get; set; } = string.Empty;

        [Required]
        public string DoctorId { get; set; } = string.Empty;

        public string? Notes { get; set; }

        [Required]
        public AppointmentStatus Status { get; set; }

        // Navigation properties
        [ForeignKey("PatientId")]
        public virtual ApplicationUser Patient { get; set; }

        [ForeignKey("DoctorId")]
        public virtual ApplicationUser Doctor { get; set; }
        public string? Diagnosis { get; set; }
        public string? Prescription { get; set; }
    }
}