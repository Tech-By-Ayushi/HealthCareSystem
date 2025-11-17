using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace HealthcareApp.WebAPI.Hubs
{
    public class AppointmentHub : Hub
    {
        // This method is used to send a notification to all connected clients.
        public async Task SendAppointmentUpdate()
        {
            await Clients.All.SendAsync("ReceiveAppointmentUpdate");
        }
    }
}