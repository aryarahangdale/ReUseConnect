using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var items = await _db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id);

        if (notification == null)
            return NotFound();

        if (notification.UserId != userId)
            return Forbid();

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _db.SaveChangesAsync();
        }

        if (!string.IsNullOrWhiteSpace(notification.Link) && Url.IsLocalUrl(notification.Link))
            return Redirect(notification.Link);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = _userManager.GetUserId(User)!;
        var unread = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        if (unread.Count > 0)
        {
            foreach (var n in unread)
                n.IsRead = true;
            await _db.SaveChangesAsync();
        }

        TempData["Success"] = "All notifications marked as read.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> BadgeCounts()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Json(new { unreadNotifications = 0, pendingIncomingRequests = 0 });

        var unreadNotifications = await _db.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead);

        var pendingIncomingRequests = 0;
        if (User.IsInRole("Individual") || User.IsInRole("Admin"))
        {
            pendingIncomingRequests = await _db.InterestRequests
                .AsNoTracking()
                .CountAsync(r => r.OwnerId == userId && r.Status == ReUseConnect.Web.Models.Enums.RequestStatus.Pending);
        }

        return Json(new { unreadNotifications, pendingIncomingRequests });
    }
}