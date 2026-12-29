using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Controllers;

[Authorize(Roles = "Individual,NGO")]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notifications;

    public ReportsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        NotificationService notifications)
    {
        _db = db;
        _userManager = userManager;
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? productId, string? reportedUserId)
    {
        await PopulateReportContextAsync(productId, reportedUserId);

        return View(new Report
        {
            ProductId = productId,
            ReportedUserId = reportedUserId
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Report model)
    {
        ModelState.Remove(nameof(Report.ReporterId));
        ModelState.Remove(nameof(Report.Status));

        if (!model.ProductId.HasValue && string.IsNullOrWhiteSpace(model.ReportedUserId))
        {
            ModelState.AddModelError("", "Select a listing or user to report.");
        }

        if (model.ProductId.HasValue && !await _db.Products.AnyAsync(p => p.Id == model.ProductId.Value))
        {
            ModelState.AddModelError(nameof(Report.ProductId), "Selected listing was not found.");
        }

        if (!string.IsNullOrWhiteSpace(model.ReportedUserId) && !await _db.Users.AnyAsync(u => u.Id == model.ReportedUserId))
        {
            ModelState.AddModelError(nameof(Report.ReportedUserId), "Selected user was not found.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateReportContextAsync(model.ProductId, model.ReportedUserId);
            return View(model);
        }

        model.ReporterId = _userManager.GetUserId(User)!;
        model.Reason = model.Reason.Trim();
        model.Status = "Open";
        model.CreatedAt = DateTime.UtcNow;

        _db.Reports.Add(model);
        await _db.SaveChangesAsync();

        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        foreach (var admin in admins)
        {
            await _notifications.CreateAsync(
                admin.Id,
                $"A new report (#{model.Id}) has been submitted and is open for review.");
        }

        TempData["Success"] = "Thank you. Your report has been submitted to the admin team.";
        return RedirectToAction("Index", "Home");
    }

    private async Task PopulateReportContextAsync(int? productId, string? reportedUserId)
    {
        string? targetLabel = null;

        if (productId.HasValue)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId.Value);
            if (product != null)
                targetLabel = $"Listing: {product.ProductName}";
        }
        else if (!string.IsNullOrWhiteSpace(reportedUserId))
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == reportedUserId);
            if (user != null)
                targetLabel = $"User: {(string.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName)}";
        }

        ViewBag.TargetLabel = targetLabel;
        ViewBag.Products = new SelectList(
            await _db.Products.OrderBy(p => p.ProductName).Select(p => new { p.Id, p.ProductName }).ToListAsync(),
            "Id",
            "ProductName",
            productId);
    }
}