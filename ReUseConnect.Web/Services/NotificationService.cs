using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Services;

public class NotificationService
{
    private readonly ApplicationDbContext _db;
    public NotificationService(ApplicationDbContext db) => _db = db;

    public async Task CreateAsync(string userId, string text, string? link = null)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Text = text,
            Link = link,
            IsRead = false
        });
        await _db.SaveChangesAsync();
    }
}