using Microsoft.EntityFrameworkCore;
using MediSynora.Data;
using MediSynora.Models;

namespace MediSynora.Services;

public class NotificationService : INotificationService
{
    private readonly MediSynoraDbContext _context;

    public NotificationService(MediSynoraDbContext context)
    {
        _context = context;
    }

    public async Task CreateAsync(string userId, string title, string message, string? icon = null, string? color = null)
    {
        var notification = new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Icon = icon,
            Color = color
        };
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Notification>> GetUserNotificationsAsync(string userId)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync();
    }

    public async Task<int> GetUnreadCountAsync(string userId)
    {
        return await _context.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    public async Task MarkAsReadAsync(int notificationId, string userId)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);
        if (notification != null)
        {
            notification.IsRead = true;
            await _context.SaveChangesAsync();
        }
    }
}