using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Models.Enums;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Controllers
{
    [Authorize(Roles = "Individual")]
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IImageUploadService _imageUploadService;

        public ProductsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IImageUploadService imageUploadService)
        {
            _context = context;
            _userManager = userManager;
            _imageUploadService = imageUploadService;
        }

        private string? CurrentUserId => _userManager.GetUserId(User);

        // GET: /Products/Browse (Public & NGO shopping catalog)
        [AllowAnonymous]
        public async Task<IActionResult> Browse(
            string? search,
            int? categoryId,
            ListingType? listingType,
            string? condition,
            string? location)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Owner)
                .AsNoTracking()
                .Where(p => p.Status == ProductStatus.Available && p.Owner != null && p.Owner.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p =>
                    p.ProductName.Contains(term) ||
                    (p.ProductType != null && p.ProductType.Contains(term)) ||
                    (p.Description != null && p.Description.Contains(term)));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (listingType.HasValue)
            {
                query = query.Where(p => p.ListingType == listingType.Value);
            }

            if (!string.IsNullOrWhiteSpace(condition))
            {
                var cond = condition.Trim();
                query = query.Where(p => p.Condition == cond);
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                var loc = location.Trim();
                query = query.Where(p => p.Location != null && p.Location.Contains(loc));
            }

            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Id)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.ListingType = listingType;
            ViewBag.Condition = condition;
            ViewBag.Location = location;

            var isVerifiedNgo = false;
            var hasOrgProfile = false;
            VerificationStatus? orgStatus = null;

            if (User.Identity?.IsAuthenticated == true && User.IsInRole("NGO"))
            {
                var userId = CurrentUserId;
                if (!string.IsNullOrEmpty(userId))
                {
                    var org = await _context.Organizations
                        .AsNoTracking()
                        .FirstOrDefaultAsync(o => o.UserId == userId);

                    hasOrgProfile = org != null;
                    orgStatus = org?.VerificationStatus;
                    isVerifiedNgo = org?.VerificationStatus == VerificationStatus.Verified;
                }
            }

            ViewBag.IsVerifiedNgo = isVerifiedNgo;
            ViewBag.HasOrganizationProfile = hasOrgProfile;
            ViewBag.OrganizationStatus = orgStatus;

            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(items);
        }

        // Alias so any link to /Products/MyListings opens /Products
        [HttpGet]
        public IActionResult MyListings() => RedirectToAction(nameof(Index));

        // GET: /Products
        public async Task<IActionResult> Index(string? search, ProductStatus? status)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var userProductsQuery = _context.Products
                .AsNoTracking()
                .Where(p => p.OwnerId == userId);

            // KPI counts across all listings owned by this user
            var statusCounts = await userProductsQuery
                .GroupBy(p => p.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            var requestStats = await _context.InterestRequests
                .AsNoTracking()
                .Where(r => r.OwnerId == userId)
                .GroupBy(r => r.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Total = g.Count(),
                    Pending = g.Count(r => r.Status == RequestStatus.Pending)
                })
                .ToDictionaryAsync(x => x.ProductId);

            var filteredQuery = userProductsQuery.Include(p => p.Category).AsQueryable();

            if (status.HasValue)
            {
                filteredQuery = filteredQuery.Where(p => p.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                filteredQuery = filteredQuery.Where(p =>
                    p.ProductName.Contains(term) ||
                    p.ProductType.Contains(term) ||
                    p.Location.Contains(term));
            }

            var items = await filteredQuery
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var viewModel = new IndividualDashboardViewModel
            {
                TotalListings = statusCounts.Values.Sum(),
                AvailableCount = statusCounts.GetValueOrDefault(ProductStatus.Available),
                UnavailableCount = statusCounts.GetValueOrDefault(ProductStatus.Unavailable),
                WithdrawnCount = statusCounts.GetValueOrDefault(ProductStatus.Withdrawn),
                PendingInterestCount = requestStats.Values.Sum(x => x.Pending),
                SearchTerm = search,
                StatusFilter = status,
                Listings = items.Select(p =>
                {
                    requestStats.TryGetValue(p.Id, out var stat);
                    return new ProductListItemViewModel
                    {
                        Id = p.Id,
                        ProductName = p.ProductName,
                        ProductType = p.ProductType,
                        CategoryName = p.Category?.Name ?? "—",
                        ListingType = p.ListingType,
                        Price = p.Price,
                        Quantity = p.Quantity,
                        Condition = p.Condition,
                        Location = p.Location,
                        ImagePath = p.ImagePath,
                        Status = p.Status,
                        CreatedAt = p.CreatedAt,
                        PendingRequestsCount = stat?.Pending ?? 0,
                        TotalRequestsCount = stat?.Total ?? 0
                    };
                }).ToList()
            };

            return View(viewModel);
        }

        // GET: /Products/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

            if (product == null)
                return NotFound();

            var reqQuery = _context.InterestRequests
                .AsNoTracking()
                .Where(r => r.ProductId == id && r.OwnerId == userId);

            var vm = new ProductDetailsViewModel
            {
                Id = product.Id,
                ProductName = product.ProductName,
                ProductType = product.ProductType,
                CategoryName = product.Category?.Name ?? "—",
                Description = product.Description,
                ListingType = product.ListingType,
                Price = product.Price,
                Quantity = product.Quantity,
                Condition = product.Condition,
                Location = product.Location,
                ImagePath = product.ImagePath,
                Status = product.Status,
                CreatedAt = product.CreatedAt,
                TotalRequestsCount = await reqQuery.CountAsync(),
                PendingRequestsCount = await reqQuery.CountAsync(r => r.Status == RequestStatus.Pending),
                AcceptedRequestsCount = await reqQuery.CountAsync(r => r.Status == RequestStatus.Accepted)
            };

            return View(vm);
        }

        // GET: /Products/Create
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);

            var vm = new ProductFormViewModel
            {
                ListingType = ListingType.Sell,
                Quantity = 1,
                Location = currentUser?.Location ?? string.Empty,
                Categories = await GetActiveCategoriesAsync()
            };

            return View(vm);
        }

        // POST: /Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            // Compulsory image upload for new listings
            if (model.ImageFile == null || model.ImageFile.Length == 0)
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Please upload a product image.");
            }

            // Server-enforced price rule
            if (model.ListingType == ListingType.Donate)
            {
                model.Price = null;
                ModelState.Remove(nameof(model.Price));
            }
            else if (!model.Price.HasValue || model.Price <= 0)
            {
                ModelState.AddModelError(nameof(model.Price), "Enter a valid price for items listed for sale.");
            }

            if (model.CategoryId.HasValue)
            {
                var categoryIsActive = await _context.Categories
                    .AsNoTracking()
                    .AnyAsync(c => c.Id == model.CategoryId.Value && c.IsActive);

                if (!categoryIsActive)
                    ModelState.AddModelError(nameof(model.CategoryId), "Selected category is invalid or inactive.");
            }

            if (!ModelState.IsValid)
            {
                model.Categories = await GetActiveCategoriesAsync(model.CategoryId);
                return View(model);
            }

            var trimmedName = model.ProductName.Trim();

            // Duplicate listing warning (non-withdrawn listing with same name & category by same owner)
            if (!model.IgnoreDuplicateWarning)
            {
                var hasDuplicate = await _context.Products
                    .AsNoTracking()
                    .AnyAsync(p =>
                        p.OwnerId == userId &&
                        p.Status != ProductStatus.Withdrawn &&
                        p.CategoryId == model.CategoryId!.Value &&
                        p.ProductName.ToLower() == trimmedName.ToLower());

                if (hasDuplicate)
                {
                    ViewBag.DuplicateWarning =
                        $"You already have an active listing named \"{trimmedName}\" in this category. " +
                        "Click \"Yes, Post Anyway\" below if this is a separate item (you will need to re-select the image if cleared).";
                    model.Categories = await GetActiveCategoriesAsync(model.CategoryId);
                    return View(model);
                }
            }

            var uploadResult = await _imageUploadService.SaveProductImageAsync(model.ImageFile!);
            if (!uploadResult.Success)
            {
                ModelState.AddModelError(nameof(model.ImageFile), uploadResult.ErrorMessage ?? "Image upload failed.");
                model.Categories = await GetActiveCategoriesAsync(model.CategoryId);
                return View(model);
            }

            var uploadedImagePath = uploadResult.RelativePath!;

            var product = new Product
            {
                ProductName = trimmedName,
                ProductType = model.ProductType.Trim(),
                CategoryId = model.CategoryId!.Value,
                Description = model.Description.Trim(),
                OwnerId = userId,
                ListingType = model.ListingType,
                Price = model.ListingType == ListingType.Sell ? model.Price : null,
                Quantity = model.Quantity,
                Condition = model.Condition.Trim(),
                Location = model.Location.Trim(),
                ImagePath = uploadedImagePath,
                Status = ProductStatus.Available,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
            }
            catch
            {
                _imageUploadService.DeleteProductImage(uploadedImagePath);
                throw;
            }

            TempData["SuccessMessage"] = $"Listing \"{product.ProductName}\" published successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Products/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

            if (product == null)
                return NotFound();

            var vm = new ProductFormViewModel
            {
                Id = product.Id,
                ProductName = product.ProductName,
                ProductType = product.ProductType,
                CategoryId = product.CategoryId,
                Description = product.Description,
                ListingType = product.ListingType,
                Price = product.Price,
                Quantity = product.Quantity,
                Condition = product.Condition,
                Location = product.Location,
                ExistingImagePath = product.ImagePath,
                Status = product.Status,
                Categories = await GetCategoriesForEditAsync(product.CategoryId)
            };

            return View(vm);
        }

        // POST: /Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

            if (product == null)
                return NotFound();

            // Require an upload ONLY if no image exists yet
            var hasExistingImage = !string.IsNullOrWhiteSpace(product.ImagePath);
            if (!hasExistingImage && (model.ImageFile == null || model.ImageFile.Length == 0))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "A product image is required.");
            }

            if (model.ListingType == ListingType.Donate)
            {
                model.Price = null;
                ModelState.Remove(nameof(model.Price));
            }
            else if (!model.Price.HasValue || model.Price <= 0)
            {
                ModelState.AddModelError(nameof(model.Price), "Enter a valid price for items listed for sale.");
            }

            if (model.CategoryId.HasValue && model.CategoryId.Value != product.CategoryId)
            {
                var categoryIsActive = await _context.Categories
                    .AsNoTracking()
                    .AnyAsync(c => c.Id == model.CategoryId.Value && c.IsActive);

                if (!categoryIsActive)
                    ModelState.AddModelError(nameof(model.CategoryId), "Selected category is invalid or inactive.");
            }

            if (!ModelState.IsValid)
            {
                model.ExistingImagePath = product.ImagePath;
                model.Status = product.Status;
                model.Categories = await GetCategoriesForEditAsync(product.CategoryId);
                return View(model);
            }

            string? newImagePath = null;
            var oldImagePath = product.ImagePath;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var uploadResult = await _imageUploadService.SaveProductImageAsync(model.ImageFile);
                if (!uploadResult.Success)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), uploadResult.ErrorMessage ?? "Image upload failed.");
                    model.ExistingImagePath = product.ImagePath;
                    model.Status = product.Status;
                    model.Categories = await GetCategoriesForEditAsync(product.CategoryId);
                    return View(model);
                }

                newImagePath = uploadResult.RelativePath;
                product.ImagePath = newImagePath;
            }

            product.ProductName = model.ProductName.Trim();
            product.ProductType = model.ProductType.Trim();
            product.CategoryId = model.CategoryId!.Value;
            product.Description = model.Description.Trim();
            product.ListingType = model.ListingType;
            product.Price = model.ListingType == ListingType.Sell ? model.Price : null;
            product.Quantity = model.Quantity;
            product.Condition = model.Condition.Trim();
            product.Location = model.Location.Trim();

            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                _imageUploadService.DeleteProductImage(newImagePath);
                throw;
            }

            // Clean up old file only after DB update succeeds
            if (!string.IsNullOrEmpty(newImagePath) && !string.Equals(oldImagePath, newImagePath, StringComparison.OrdinalIgnoreCase))
            {
                _imageUploadService.DeleteProductImage(oldImagePath);
            }

            TempData["SuccessMessage"] = $"Listing \"{product.ProductName}\" updated.";
            return RedirectToAction(nameof(Details), new { id = product.Id });
        }

        // POST: /Products/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, ProductStatus status, string? returnUrl = null)
        {
            if (!Enum.IsDefined(typeof(ProductStatus), status))
                return BadRequest();

            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

            if (product == null)
                return NotFound();

            product.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"\"{product.ProductName}\" marked as {status}.";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }

        private async Task<List<SelectListItem>> GetActiveCategoriesAsync(int? selectedId = null)
        {
            return await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                    Selected = selectedId.HasValue && c.Id == selectedId.Value
                })
                .ToListAsync();
        }

        private async Task<List<SelectListItem>> GetCategoriesForEditAsync(int currentCategoryId)
        {
            return await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive || c.Id == currentCategoryId)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.IsActive ? c.Name : $"{c.Name} (Inactive)",
                    Selected = c.Id == currentCategoryId
                })
                .ToListAsync();
        }
    }
}