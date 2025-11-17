using Microsoft.AspNetCore.Identity;

namespace HealthcareApp.Core.Entities
{
    public class ApplicationUser : IdentityUser
    {
        // You can add other properties like FirstName, LastName, etc.

        public string? RefreshToken { get; set; }
        public DateTime RefreshTokenExpiryTime { get; set; }
        // A user can be a patient for many appointments
        public virtual ICollection<Appointment> PatientAppointments { get; set; } = new List<Appointment>();

        // A user can be a doctor for many appointments
        public virtual ICollection<Appointment> DoctorAppointments { get; set; } = new List<Appointment>();
    }
}