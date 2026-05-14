using MediSynora.Models;

namespace MediSynora.Services;

public interface INotificationService
{
    Task CreateAsync(string userId, string title, string message, string? icon = null, string? color = null);
    Task<List<Notification>> GetUserNotificationsAsync(string userId);
    Task<int> GetUnreadCountAsync(string userId);
    Task MarkAsReadAsync(int notificationId, string userId);
}