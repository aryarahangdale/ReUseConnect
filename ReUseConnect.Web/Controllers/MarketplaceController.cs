using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Controllers;

public class MarketplaceController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public MarketplaceController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET: /Marketplace
    public async Task<IActionResult> Index(
        string? searchTerm,
        int? categoryId,
        ListingType? listingType,
        string? location,
        decimal? maxPrice,
        string? sortBy = "newest")
    {
        var normalizedSort = string.IsNullOrWhiteSpace(sortBy)
            ? "newest"
            : sortBy.Trim().ToLowerInvariant();

        var query = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Owner)
            .Where(p => p.Status == ProductStatus.Available && p.Owner != null && p.Owner.IsActive);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(p =>
                p.ProductName.ToLower().Contains(term) ||
                (p.ProductType != null && p.ProductType.ToLower().Contains(term)) ||
                (p.Description != null && p.Description.ToLower().Contains(term)));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (listingType.HasValue)
        {
            query = query.Where(p => p.ListingType == listingType.Value);
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            var loc = location.Trim().ToLower();
            query = query.Where(p => p.Location != null && p.Location.ToLower().Contains(loc));
        }

        if (maxPrice.HasValue && maxPrice.Value >= 0)
        {
            query = query.Where(p =>
                p.ListingType == ListingType.Donate ||
                p.Price <= maxPrice.Value);
        }

        query = normalizedSort switch
        {
            "price_asc" => query.OrderBy(p => p.Price).ThenByDescending(p => p.CreatedAt),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenByDescending(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var categories = await _db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var products = await query.ToListAsync();

        var vm = new MarketplaceIndexViewModel
        {
            SearchTerm = searchTerm,
            CategoryId = categoryId,
            ListingType = listingType,
            Location = location,
            MaxPrice = maxPrice,
            SortBy = normalizedSort,
            Categories = categories,
            Products = products
        };

        if (User.Identity?.IsAuthenticated == true && User.IsInRole("NGO"))
        {
            var userId = _userManager.GetUserId(User);
            if (!string.IsNullOrEmpty(userId))
            {
                var org = await _db.Organizations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o => o.UserId == userId);

                vm.HasOrganizationProfile = org != null;
                vm.OrganizationStatus = org?.VerificationStatus;
                vm.IsVerifiedNgo = org?.VerificationStatus == VerificationStatus.Verified;
            }
        }

        return View(vm);
    }

    // GET: /Marketplace/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
            return NotFound();

        var userId = User.Identity?.IsAuthenticated == true
            ? _userManager.GetUserId(User)
            : null;

        var isOwner = !string.IsNullOrEmpty(userId) && product.OwnerId == userId;
        var isAdmin = User.IsInRole("Admin");

        InterestRequest? existingRequest = null;
        if (!string.IsNullOrEmpty(userId))
        {
            existingRequest = await _db.InterestRequests
                .AsNoTracking()
                .Where(r => r.ProductId == id && r.RequesterId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync();
        }

        // Hide unavailable/withdrawn listings unless viewer is owner, Admin, or has a request
        if (product.Status != ProductStatus.Available && !isOwner && !isAdmin && existingRequest == null)
            return NotFound();

        var vm = new MarketplaceDetailsViewModel
        {
            Product = product,
            CategoryName = product.Category?.Name ?? "Uncategorized",
            OwnerName = !string.IsNullOrWhiteSpace(product.Owner?.FullName)
                ? product.Owner.FullName
                : (product.Owner?.UserName ?? "Individual Member"),
            IsOwner = isOwner,
            ExistingRequest = existingRequest
        };

        if (!string.IsNullOrEmpty(userId) && User.IsInRole("NGO"))
        {
            var org = await _db.Organizations
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.UserId == userId);

            vm.HasOrganizationProfile = org != null;
            vm.OrganizationStatus = org?.VerificationStatus;
            vm.IsVerifiedNgo = org?.VerificationStatus == VerificationStatus.Verified;
        }

        return View(vm);
    }
}