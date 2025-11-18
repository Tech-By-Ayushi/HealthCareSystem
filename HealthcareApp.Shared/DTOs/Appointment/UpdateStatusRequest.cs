using HealthcareApp.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace HealthcareApp.Shared.DTOs.Appointment
{
    public class UpdateStatusRequest
    {
        [Required]
        public AppointmentStatus NewStatus { get; set; }
        
    }
}