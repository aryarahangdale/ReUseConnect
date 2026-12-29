using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Controllers;

[Authorize(Roles = "NGO")]
public class OrganizationsController : Controller
{
    private const long MaxDocumentBytes = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] AllowedExtensions = { ".pdf", ".jpg", ".jpeg", ".png" };

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public OrganizationsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
    }

    // GET: /Organizations/Profile
    public async Task<IActionResult> Profile()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var organization = await _db.Organizations
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.UserId == userId);

        return View(organization);
    }

    // GET: /Organizations/Edit
    public async Task<IActionResult> Edit()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var existing = await _db.Organizations
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.UserId == userId);

        var model = existing == null
            ? new OrganizationFormViewModel()
            : new OrganizationFormViewModel
            {
                Id = existing.Id,
                OrganizationName = existing.OrganizationName,
                RegistrationNumber = existing.RegistrationNumber,
                Address = existing.Address,
                ExistingDocumentPath = existing.DocumentPath,
                VerificationStatus = existing.VerificationStatus
            };

        return View(model);
    }

    // POST: /Organizations/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(OrganizationFormViewModel model)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var existing = await _db.Organizations
            .FirstOrDefaultAsync(o => o.UserId == userId);

        var hasNewFile = model.VerificationDocument != null && model.VerificationDocument.Length > 0;
        var hasExistingFile = existing != null && !string.IsNullOrWhiteSpace(existing.DocumentPath);

        if (!hasNewFile && !hasExistingFile)
        {
            ModelState.AddModelError(
                nameof(model.VerificationDocument),
                "Please upload a verification document (PDF, JPG, or PNG).");
        }

        string? validatedExt = null;
        if (hasNewFile)
        {
            var file = model.VerificationDocument!;
            validatedExt = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(validatedExt))
            {
                ModelState.AddModelError(
                    nameof(model.VerificationDocument),
                    "Only PDF, JPG, JPEG, and PNG files are allowed.");
            }
            else if (file.Length > MaxDocumentBytes)
            {
                ModelState.AddModelError(
                    nameof(model.VerificationDocument),
                    "File size must be 5 MB or smaller.");
            }
            else if (!await HasValidSignatureAsync(file, validatedExt))
            {
                ModelState.AddModelError(
                    nameof(model.VerificationDocument),
                    "The uploaded file content does not match its extension.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.Id = existing?.Id;
            model.ExistingDocumentPath = existing?.DocumentPath;
            model.VerificationStatus = existing?.VerificationStatus;
            return View(model);
        }

        var cleanName = model.OrganizationName.Trim();
        var cleanRegNo = model.RegistrationNumber.Trim();
        var cleanAddress = model.Address.Trim();

        string? savedDocumentPath = existing?.DocumentPath;
        if (hasNewFile && validatedExt != null)
        {
            var docsDir = Path.Combine(_env.WebRootPath, "uploads", "documents");
            Directory.CreateDirectory(docsDir);

            var uniqueName = $"{Guid.NewGuid():N}{validatedExt}";
            var fullPath = Path.Combine(docsDir, uniqueName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await model.VerificationDocument!.CopyToAsync(stream);
            }

            // Safely remove old document if replacing
            if (!string.IsNullOrWhiteSpace(existing?.DocumentPath))
            {
                var oldFileName = Path.GetFileName(existing.DocumentPath);
                var oldFullPath = Path.Combine(docsDir, oldFileName);
                if (System.IO.File.Exists(oldFullPath))
                {
                    System.IO.File.Delete(oldFullPath);
                }
            }

            savedDocumentPath = $"/uploads/documents/{uniqueName}";
        }

        if (existing == null)
        {
            var newOrg = new Organization
            {
                UserId = userId,
                OrganizationName = cleanName,
                RegistrationNumber = cleanRegNo,
                Address = cleanAddress,
                DocumentPath = savedDocumentPath,
                VerificationStatus = VerificationStatus.Pending
            };

            _db.Organizations.Add(newOrg);
            TempData["Success"] = "NGO profile submitted! It is now pending Admin verification.";
        }
        else
        {
            var needsReReview =
                existing.VerificationStatus == VerificationStatus.Rejected ||
                hasNewFile ||
                !string.Equals(existing.RegistrationNumber, cleanRegNo, StringComparison.OrdinalIgnoreCase);

            existing.OrganizationName = cleanName;
            existing.RegistrationNumber = cleanRegNo;
            existing.Address = cleanAddress;
            existing.DocumentPath = savedDocumentPath;

            if (needsReReview)
            {
                existing.VerificationStatus = VerificationStatus.Pending;
                TempData["Success"] = "Profile updated and resubmitted for Admin verification.";
            }
            else
            {
                TempData["Success"] = "NGO profile updated successfully.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Profile));
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string ext)
    {
        var header = new byte[8];
        using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header, 0, header.Length);

        return ext switch
        {
            ".pdf" => bytesRead >= 4 &&
                      header[0] == 0x25 && header[1] == 0x50 &&
                      header[2] == 0x44 && header[3] == 0x46, // %PDF

            ".jpg" or ".jpeg" => bytesRead >= 3 &&
                                 header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,

            ".png" => bytesRead >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,

            _ => false
        };
    }
}