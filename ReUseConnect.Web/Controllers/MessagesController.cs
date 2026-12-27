using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Controllers;

[Authorize(Roles = "Individual,NGO")]
public class MessagesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notifications;

    public MessagesController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        NotificationService notifications)
    {
        _db = db;
        _userManager = userManager;
        _notifications = notifications;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;

        var requests = await _db.InterestRequests
            .Include(r => r.Product)
            .Include(r => r.Owner)
            .Include(r => r.Requester)
            .Where(r => r.OwnerId == userId || r.RequesterId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var requestIds = requests.Select(r => r.Id).ToList();
        var unreadByRequest = await _db.Messages
            .Where(m => requestIds.Contains(m.InterestRequestId) && m.SenderId != userId && !m.IsRead)
            .GroupBy(m => m.InterestRequestId)
            .Select(g => new { RequestId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RequestId, x => x.Count);

        var model = requests.Select(r =>
        {
            var other = r.OwnerId == userId ? r.Requester : r.Owner;
            var displayName = !string.IsNullOrWhiteSpace(other?.FullName)
                ? other.FullName
                : (other?.UserName ?? "Participant");

            return new MessageThreadSummaryViewModel
            {
                Request = r,
                UnreadCount = unreadByRequest.TryGetValue(r.Id, out var c) ? c : 0,
                OtherPartyName = displayName
            };
        }).ToList();

        return View(model);
    }

    public async Task<IActionResult> Thread(int id)
    {
        var userId = _userManager.GetUserId(User)!;

        var request = await _db.InterestRequests
            .Include(r => r.Product)
            .Include(r => r.Owner)
            .Include(r => r.Requester)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
            return NotFound();

        if (request.OwnerId != userId && request.RequesterId != userId)
            return Forbid();

        var messages = await _db.Messages
            .Include(m => m.Sender)
            .Where(m => m.InterestRequestId == id)
            .OrderBy(m => m.SentAt)
            .ToListAsync();

        var unread = messages.Where(m => m.SenderId != userId && !m.IsRead).ToList();
        if (unread.Count > 0)
        {
            foreach (var msg in unread)
                msg.IsRead = true;
            await _db.SaveChangesAsync();
        }

        var isOwner = request.OwnerId == userId;
        var model = new MessageThreadViewModel
        {
            Request = request,
            Messages = messages,
            OtherParty = isOwner ? request.Requester : request.Owner,
            IApprovedContact = isOwner ? request.OwnerApprovedContactShare : request.RequesterApprovedContactShare,
            OtherApprovedContact = isOwner ? request.RequesterApprovedContactShare : request.OwnerApprovedContactShare,
            BothApprovedContact = request.OwnerApprovedContactShare && request.RequesterApprovedContactShare
        };

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int interestRequestId, string messageText)
    {
        var userId = _userManager.GetUserId(User)!;

        var request = await _db.InterestRequests
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == interestRequestId);

        if (request == null)
            return NotFound();

        if (request.OwnerId != userId && request.RequesterId != userId)
            return Forbid();

        var trimmed = (messageText ?? "").Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            TempData["Error"] = "Message cannot be empty.";
            return RedirectToAction(nameof(Thread), new { id = interestRequestId });
        }

        if (trimmed.Length > 2000)
        {
            TempData["Error"] = "Message must be 2000 characters or fewer.";
            return RedirectToAction(nameof(Thread), new { id = interestRequestId });
        }

        _db.Messages.Add(new Message
        {
            InterestRequestId = interestRequestId,
            SenderId = userId,
            MessageText = trimmed,
            SentAt = DateTime.UtcNow,
            IsRead = false
        });
        await _db.SaveChangesAsync();

        var otherUserId = request.OwnerId == userId ? request.RequesterId : request.OwnerId;
        var link = Url.Action(nameof(Thread), "Messages", new { id = interestRequestId });
        await _notifications.CreateAsync(otherUserId, $"New message regarding \"{request.Product?.ProductName ?? "listing"}\".", link);

        return RedirectToAction(nameof(Thread), new { id = interestRequestId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveContactShare(int id)
    {
        var userId = _userManager.GetUserId(User)!;

        var request = await _db.InterestRequests
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
            return NotFound();

        if (request.OwnerId != userId && request.RequesterId != userId)
            return Forbid();

        if (request.OwnerId == userId)
            request.OwnerApprovedContactShare = true;
        else
            request.RequesterApprovedContactShare = true;

        await _db.SaveChangesAsync();

        var otherUserId = request.OwnerId == userId ? request.RequesterId : request.OwnerId;
        var link = Url.Action(nameof(Thread), "Messages", new { id = request.Id });
        var note = request.OwnerApprovedContactShare && request.RequesterApprovedContactShare
            ? $"Both parties approved contact sharing for \"{request.Product?.ProductName ?? "listing"}\". Contact details are now unlocked."
            : $"The other party approved sharing contact details for \"{request.Product?.ProductName ?? "listing"}\". Approve on your side to unlock.";

        await _notifications.CreateAsync(otherUserId, note, link);
        TempData["Success"] = request.OwnerApprovedContactShare && request.RequesterApprovedContactShare
            ? "Contact details are now mutually unlocked."
            : "Your approval is saved. Waiting for the other party to approve.";

        return RedirectToAction(nameof(Thread), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeContactShare(int id)
    {
        var userId = _userManager.GetUserId(User)!;

        var request = await _db.InterestRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (request == null)
            return NotFound();

        if (request.OwnerId != userId && request.RequesterId != userId)
            return Forbid();

        if (request.OwnerId == userId)
            request.OwnerApprovedContactShare = false;
        else
            request.RequesterApprovedContactShare = false;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Your contact-sharing approval has been withdrawn.";

        return RedirectToAction(nameof(Thread), new { id });
    }
}
