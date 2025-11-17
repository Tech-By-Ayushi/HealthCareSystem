namespace HealthcareApp.Application.Contracts
{
    public interface IAppointmentNotifier
    {
        Task SendAppointmentUpdateAsync();
    }
}