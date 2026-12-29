using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Models.Enums;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Controllers;

[Authorize]
public class RequestsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notificationService;

    public RequestsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        NotificationService notificationService)
    {
        _db = db;
        _userManager = userManager;
        _notificationService = notificationService;
    }

    // GET: /Requests/MyRequests (NGO)
    [Authorize(Roles = "NGO")]
    public async Task<IActionResult> MyRequests()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var requests = await _db.InterestRequests
            .AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.Owner)
            .Where(r => r.RequesterId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var rows = requests.Select(r =>
        {
            var bothApproved = r.OwnerApprovedContactShare && r.RequesterApprovedContactShare;
            var ownerName = !string.IsNullOrWhiteSpace(r.Owner?.FullName)
                ? r.Owner.FullName
                : (r.Owner?.UserName ?? "Listing Owner");

            return new InterestRequestRowViewModel
            {
                RequestId = r.Id,
                ProductId = r.ProductId,
                ProductName = r.Product?.ProductName ?? "Listing",
                ProductImagePath = r.Product?.ImagePath,
                ListingType = r.Product?.ListingType ?? ListingType.Donate,
                Price = r.Product?.Price,
                OtherPartyName = ownerName,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                IsIncoming = false,
                OwnerApprovedContactShare = r.OwnerApprovedContactShare,
                RequesterApprovedContactShare = r.RequesterApprovedContactShare,
                OtherPartyEmail = bothApproved ? r.Owner?.Email : null,
                OtherPartyPhone = bothApproved ? r.Owner?.PhoneNumber : null
            };
        }).ToList();

        return View(rows);
    }

    // GET: /Requests/Incoming (Individual / listing owner)
    [Authorize(Roles = "Individual,Admin")]
    public async Task<IActionResult> Incoming()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var requests = await _db.InterestRequests
            .AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.Requester)
            .Where(r => r.OwnerId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var requesterIds = requests.Select(r => r.RequesterId).Distinct().ToList();
        var orgNames = await _db.Organizations
            .AsNoTracking()
            .Where(o => requesterIds.Contains(o.UserId))
            .ToDictionaryAsync(o => o.UserId, o => o.OrganizationName);

        var rows = requests.Select(r =>
        {
            var bothApproved = r.OwnerApprovedContactShare && r.RequesterApprovedContactShare;
            var personName = !string.IsNullOrWhiteSpace(r.Requester?.FullName)
                ? r.Requester.FullName
                : (r.Requester?.UserName ?? "NGO Member");

            var displayName = orgNames.TryGetValue(r.RequesterId, out var orgName) && !string.IsNullOrWhiteSpace(orgName)
                ? $"{orgName} ({personName})"
                : personName;

            return new InterestRequestRowViewModel
            {
                RequestId = r.Id,
                ProductId = r.ProductId,
                ProductName = r.Product?.ProductName ?? "Listing",
                ProductImagePath = r.Product?.ImagePath,
                ListingType = r.Product?.ListingType ?? ListingType.Donate,
                Price = r.Product?.Price,
                OtherPartyName = displayName,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                IsIncoming = true,
                OwnerApprovedContactShare = r.OwnerApprovedContactShare,
                RequesterApprovedContactShare = r.RequesterApprovedContactShare,
                OtherPartyEmail = bothApproved ? r.Requester?.Email : null,
                OtherPartyPhone = bothApproved ? r.Requester?.PhoneNumber : null
            };
        }).ToList();

        return View(rows);
    }

    // POST: /Requests/Create
    [HttpPost]
    [Authorize(Roles = "NGO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int productId)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var org = await _db.Organizations
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.UserId == userId);

        if (org == null || org.VerificationStatus != VerificationStatus.Verified)
        {
            TempData["Error"] = "Only verified NGOs can send interest requests. Please complete verification first.";
            return RedirectToAction("Profile", "Organizations");
        }

        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product == null || product.Owner == null || !product.Owner.IsActive)
        {
            TempData["Error"] = "Listing not found or no longer active.";
            return RedirectToAction("Index", "Marketplace");
        }

        if (product.OwnerId == userId)
        {
            TempData["Error"] = "You cannot send a request on your own listing.";
            return RedirectToAction("Details", "Marketplace", new { id = productId });
        }

        if (product.Status != ProductStatus.Available)
        {
            TempData["Error"] = "This listing is no longer available for requests.";
            return RedirectToAction("Details", "Marketplace", new { id = productId });
        }

        var existingActive = await _db.InterestRequests
            .AsNoTracking()
            .AnyAsync(r =>
                r.ProductId == productId &&
                r.RequesterId == userId &&
                r.Status != RequestStatus.Cancelled);

        if (existingActive)
        {
            TempData["Error"] = "You already have a request for this listing.";
            return RedirectToAction("Details", "Marketplace", new { id = productId });
        }

        var request = new InterestRequest
        {
            ProductId = productId,
            OwnerId = product.OwnerId,
            RequesterId = userId,
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            OwnerApprovedContactShare = false,
            RequesterApprovedContactShare = false
        };

        _db.InterestRequests.Add(request);
        await _db.SaveChangesAsync();

        await _notificationService.CreateAsync(
            product.OwnerId,
            $"{org.OrganizationName} sent an interest request for \"{product.ProductName}\".");

        TempData["Success"] = $"Interest request sent for \"{product.ProductName}\".";
        return RedirectToAction(nameof(MyRequests));
    }

    // POST: /Requests/Cancel
    [HttpPost]
    [Authorize(Roles = "NGO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var request = await _db.InterestRequests
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id && r.RequesterId == userId);

        if (request == null)
            return NotFound();

        if (request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Only pending requests can be cancelled.";
            return RedirectToAction(nameof(MyRequests));
        }

        request.Status = RequestStatus.Cancelled;
        await _db.SaveChangesAsync();

        await _notificationService.CreateAsync(
            request.OwnerId,
            $"An interest request for \"{request.Product?.ProductName ?? "your listing"}\" was cancelled.");

        TempData["Success"] = "Request cancelled.";
        return RedirectToAction(nameof(MyRequests));
    }

    // POST: /Requests/Accept
    [HttpPost]
    [Authorize(Roles = "Individual,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var request = await _db.InterestRequests
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id && r.OwnerId == userId);

        if (request == null)
            return NotFound();

        if (request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Only pending requests can be accepted.";
            return RedirectToAction(nameof(Incoming));
        }

        if (request.Product == null)
        {
            TempData["Error"] = "Associated listing was not found.";
            return RedirectToAction(nameof(Incoming));
        }

        if (request.Product.Status != ProductStatus.Available)
        {
            TempData["Error"] = "This listing is no longer available.";
            return RedirectToAction(nameof(Incoming));
        }

        request.Status = RequestStatus.Accepted;
        request.Product.Status = ProductStatus.Unavailable;

        // Auto-decline any other pending requests for this same product
        var otherPendingRequests = await _db.InterestRequests
            .Where(r =>
                r.ProductId == request.ProductId &&
                r.Id != request.Id &&
                r.Status == RequestStatus.Pending)
            .ToListAsync();

        foreach (var other in otherPendingRequests)
        {
            other.Status = RequestStatus.Declined;
        }

        await _db.SaveChangesAsync();

        await _notificationService.CreateAsync(
            request.RequesterId,
            $"Your interest request for \"{request.Product.ProductName}\" was accepted! You can now chat and approve contact sharing.");

        foreach (var other in otherPendingRequests)
        {
            await _notificationService.CreateAsync(
                other.RequesterId,
                $"\"{request.Product.ProductName}\" is no longer available, so your request was declined.");
        }

        TempData["Success"] = "Request accepted! The listing is now marked Unavailable. Use Chat or Approve Contact Share to coordinate handover.";
        return RedirectToAction(nameof(Incoming));
    }

    // POST: /Requests/Decline
    [HttpPost]
    [Authorize(Roles = "Individual,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decline(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var request = await _db.InterestRequests
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id && r.OwnerId == userId);

        if (request == null)
            return NotFound();

        if (request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Only pending requests can be declined.";
            return RedirectToAction(nameof(Incoming));
        }

        request.Status = RequestStatus.Declined;
        await _db.SaveChangesAsync();

        await _notificationService.CreateAsync(
            request.RequesterId,
            $"Your interest request for \"{request.Product?.ProductName ?? "a listing"}\" was declined.");

        TempData["Success"] = "Request declined.";
        return RedirectToAction(nameof(Incoming));
    }

    // POST: /Requests/ApproveContactShare
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveContactShare(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var request = await _db.InterestRequests
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
            return NotFound();

        var isOwner = request.OwnerId == userId;
        var isRequester = request.RequesterId == userId;
        if (!isOwner && !isRequester)
            return Forbid();

        var redirectAction = isOwner ? nameof(Incoming) : nameof(MyRequests);

        if (request.Status != RequestStatus.Accepted)
        {
            TempData["Error"] = "Contact sharing is only available for accepted requests.";
            return RedirectToAction(redirectAction);
        }

        var itemName = request.Product?.ProductName ?? "the listing";

        if (isOwner && !request.OwnerApprovedContactShare)
        {
            request.OwnerApprovedContactShare = true;
            await _db.SaveChangesAsync();

            var msg = request.RequesterApprovedContactShare
                ? $"Both parties approved contact sharing for \"{itemName}\". Contact details are now unlocked."
                : $"The listing owner approved contact sharing for \"{itemName}\". Approve on your side to unlock details.";

            await _notificationService.CreateAsync(request.RequesterId, msg);
        }
        else if (isRequester && !request.RequesterApprovedContactShare)
        {
            request.RequesterApprovedContactShare = true;
            await _db.SaveChangesAsync();

            var msg = request.OwnerApprovedContactShare
                ? $"Both parties approved contact sharing for \"{itemName}\". Contact details are now unlocked."
                : $"The NGO approved contact sharing for \"{itemName}\". Approve on your side to unlock details.";

            await _notificationService.CreateAsync(request.OwnerId, msg);
        }

        TempData["Success"] = request.OwnerApprovedContactShare && request.RequesterApprovedContactShare
            ? "Contact details are now unlocked for both parties!"
            : "Your contact share approval is saved. Waiting for the other party to approve.";

        return RedirectToAction(redirectAction);
    }
}