using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Models.Enums;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notifications;

    public AdminController(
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
        var model = new AdminDashboardViewModel
        {
            PendingOrganizations = await _db.Organizations.CountAsync(o => o.VerificationStatus == VerificationStatus.Pending),
            OpenReports = await _db.Reports.CountAsync(r => r.Status == "Open"),
            TotalProducts = await _db.Products.CountAsync(),
            TotalUsers = await _db.Users.CountAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> Organizations()
    {
        var items = await _db.Organizations
            .Include(o => o.User)
            .OrderBy(o => o.VerificationStatus)
            .ThenBy(o => o.OrganizationName)
            .ToListAsync();

        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOrganization(int id)
    {
        var org = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == id);
        if (org == null)
            return NotFound();

        org.VerificationStatus = VerificationStatus.Verified;
        await _db.SaveChangesAsync();

        await _notifications.CreateAsync(org.UserId, $"Your organization \"{org.OrganizationName}\" has been verified.");
        TempData["Success"] = $"{org.OrganizationName} marked as Verified.";
        return RedirectToAction(nameof(Organizations));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectOrganization(int id)
    {
        var org = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == id);
        if (org == null)
            return NotFound();

        org.VerificationStatus = VerificationStatus.Rejected;
        await _db.SaveChangesAsync();

        await _notifications.CreateAsync(org.UserId, $"Your organization \"{org.OrganizationName}\" verification was rejected. Please review your details.");
        TempData["Success"] = $"{org.OrganizationName} marked as Rejected.";
        return RedirectToAction(nameof(Organizations));
    }

    public async Task<IActionResult> Reports()
    {
        var reports = await _db.Reports
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var users = await _db.Users
            .ToDictionaryAsync(
                u => u.Id,
                u => string.IsNullOrWhiteSpace(u.FullName) ? (u.Email ?? u.UserName ?? u.Id) : u.FullName);

        var products = await _db.Products
            .ToDictionaryAsync(p => p.Id, p => p.ProductName);

        var rows = reports.Select(r =>
        {
            var reporter = users.TryGetValue(r.ReporterId, out var rName) ? rName : "Unknown";
            var target = "N/A";
            if (r.ProductId.HasValue && products.TryGetValue(r.ProductId.Value, out var pName))
                target = $"Listing: {pName}";
            else if (!string.IsNullOrWhiteSpace(r.ReportedUserId) && users.TryGetValue(r.ReportedUserId, out var uName))
                target = $"User: {uName}";

            return new AdminReportRowViewModel
            {
                Report = r,
                ReporterName = reporter,
                TargetLabel = target
            };
        }).ToList();

        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> ReportDetails(int id)
    {
        var report = await _db.Reports
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report == null)
            return NotFound();

        var reporter = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == report.ReporterId);

        Product? product = null;
        if (report.ProductId.HasValue)
        {
            product = await _db.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == report.ProductId.Value);
        }

        ApplicationUser? reportedUser = null;
        if (!string.IsNullOrWhiteSpace(report.ReportedUserId))
        {
            reportedUser = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == report.ReportedUserId);
        }
        else if (product?.Owner != null)
        {
            reportedUser = product.Owner;
        }

        var vm = new AdminReportDetailsViewModel
        {
            ReportId = report.Id,
            Reason = report.Reason,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            ReporterName = reporter == null
                ? "Unknown"
                : (string.IsNullOrWhiteSpace(reporter.FullName) ? (reporter.Email ?? reporter.UserName ?? reporter.Id) : reporter.FullName),
            ReporterEmail = reporter?.Email ?? "—",

            ProductId = product?.Id,
            ProductName = product?.ProductName,
            ProductType = product?.ProductType,
            CategoryName = product?.Category?.Name ?? "—",
            ProductDescription = product?.Description,
            ListingType = product?.ListingType,
            Price = product?.Price,
            Quantity = product?.Quantity,
            Condition = product?.Condition,
            Location = product?.Location,
            ImagePath = product?.ImagePath,
            ProductStatus = product?.Status,

            ReportedUserId = reportedUser?.Id,
            ReportedUserName = reportedUser == null
                ? null
                : (string.IsNullOrWhiteSpace(reportedUser.FullName) ? (reportedUser.Email ?? reportedUser.UserName ?? reportedUser.Id) : reportedUser.FullName),
            ReportedUserEmail = reportedUser?.Email,
            ReportedUserIsActive = reportedUser?.IsActive
        };

        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveReport(int id)
    {
        var report = await _db.Reports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
            return NotFound();

        if (report.Status != "Open")
        {
            TempData["Error"] = $"Report #{id} is already {report.Status}.";
            return RedirectToAction(nameof(Reports));
        }

        report.Status = "Resolved";
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Report #{id} marked Resolved.";
        return RedirectToAction(nameof(Reports));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DismissReport(int id)
    {
        var report = await _db.Reports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
            return NotFound();

        if (report.Status != "Open")
        {
            TempData["Error"] = $"Report #{id} is already {report.Status}.";
            return RedirectToAction(nameof(Reports));
        }

        report.Status = "Dismissed";
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Report #{id} dismissed.";
        return RedirectToAction(nameof(Reports));
    }

    public async Task<IActionResult> Products()
    {
        var products = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Owner)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return View(products);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetProductStatus(int id, ProductStatus status, string? returnUrl = null)
    {
        if (!Enum.IsDefined(status))
            return BadRequest();

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return NotFound();

        product.Status = status;
        await _db.SaveChangesAsync();

        if (status == ProductStatus.Unavailable)
        {
            await _notifications.CreateAsync(product.OwnerId, $"Your listing \"{product.ProductName}\" was marked unavailable by an admin.");
        }
        else if (status == ProductStatus.Withdrawn)
        {
            await _notifications.CreateAsync(product.OwnerId, $"Your listing \"{product.ProductName}\" was withdrawn by an admin.");
        }

        TempData["Success"] = $"Listing \"{product.ProductName}\" updated to {status}.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Users()
    {
        var users = await _db.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var rows = new List<AdminUserRowViewModel>();
        foreach (var user in users)
        {
            rows.Add(new AdminUserRowViewModel
            {
                User = user,
                Roles = await _userManager.GetRolesAsync(user)
            });
        }

        ViewBag.CurrentUserId = _userManager.GetUserId(User);
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(string id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (id == currentUserId)
        {
            TempData["Error"] = "You cannot deactivate your own admin account.";
            return RedirectToAction(nameof(Users));
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return NotFound();

        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{user.Email} is now {(user.IsActive ? "Active" : "Inactive")}.";
        return RedirectToAction(nameof(Users));
    }
}