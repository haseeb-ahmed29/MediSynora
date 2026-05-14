using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MediSynora.Hubs;

[Authorize]
public class PortalHub : Hub
{
    public async Task JoinAppointment(string appointmentId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"appointment-{appointmentId}");
    }

    public async Task SendAppointmentMessage(string appointmentId, string senderName, string message)
    {
        await Clients.Group($"appointment-{appointmentId}")
            .SendAsync("ReceiveAppointmentMessage", senderName, message, DateTime.UtcNow);
    }

    public async Task SendNotification(string userId, string title, string message)
    {
        await Clients.User(userId).SendAsync("ReceiveNotification", title, message, DateTime.UtcNow);
    }
}
