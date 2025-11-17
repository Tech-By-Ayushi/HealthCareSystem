using HealthcareApp.Core.Entities;
using HealthcareApp.Core.Enums; // <-- Add this
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Infrastructure.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        // --- ADD THIS DbSet ---
        public DbSet<Appointment> Appointments { get; set; }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // --- ADD THIS CONFIGURATION ---

            // Configure the Appointment entity
            builder.Entity<Appointment>(entity =>
            {
                // Configure the Patient relationship
                // An Appointment has one Patient, a Patient can have many Appointments
                entity.HasOne(a => a.Patient)
                    .WithMany(u => u.PatientAppointments)
                    .HasForeignKey(a => a.PatientId)
                    .OnDelete(DeleteBehavior.ClientSetNull); // Avoid cascade delete issues

                // Configure the Doctor relationship
                // An Appointment has one Doctor, a Doctor can have many Appointments
                entity.HasOne(a => a.Doctor)
                    .WithMany(u => u.DoctorAppointments)
                    .HasForeignKey(a => a.DoctorId)
                    .OnDelete(DeleteBehavior.ClientSetNull); // Avoid cascade delete issues
            });

            // Configure AppointmentStatus to be stored as a string in the DB
            builder.Entity<Appointment>()
                .Property(a => a.Status)
                .HasConversion(
                    s => s.ToString(),
                    s => (AppointmentStatus)Enum.Parse(typeof(AppointmentStatus), s)
                );

            // --- END OF ADDITION ---
        }
    }
}