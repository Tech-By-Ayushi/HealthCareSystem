using HealthcareApp.Application.Contracts;
using HealthcareApp.WebAPI.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace HealthcareApp.WebAPI.Services
{
    public class AppointmentNotifier : IAppointmentNotifier
    {
        private readonly IHubContext<AppointmentHub> _hubContext;

        public AppointmentNotifier(IHubContext<AppointmentHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task SendAppointmentUpdateAsync()
        {
            await _hubContext.Clients.All.SendAsync("ReceiveAppointmentUpdate");
        }
    }
}