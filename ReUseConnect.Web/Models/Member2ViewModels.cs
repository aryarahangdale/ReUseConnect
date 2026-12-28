using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Models
{
    public class ProductFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Product name is required.")]
        [StringLength(100, ErrorMessage = "Product name cannot exceed 100 characters.")]
        [Display(Name = "Product Name")]
        public string ProductName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Product type is required.")]
        [StringLength(80, ErrorMessage = "Product type cannot exceed 80 characters.")]
        [Display(Name = "Product Type")]
        public string ProductType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select an active category.")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(1500, ErrorMessage = "Description cannot exceed 1500 characters.")]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Listing Type")]
        public ListingType ListingType { get; set; } = ListingType.Sell;

        [Range(0, 10000000, ErrorMessage = "Enter a valid non-negative price.")]
        [Display(Name = "Price (₹)")]
        public decimal? Price { get; set; }

        [Required(ErrorMessage = "Quantity is required.")]
        [Range(1, 10000, ErrorMessage = "Quantity must be between 1 and 10,000.")]
        public int Quantity { get; set; } = 1;

        [Required(ErrorMessage = "Condition is required.")]
        [StringLength(60, ErrorMessage = "Condition cannot exceed 60 characters.")]
        public string Condition { get; set; } = string.Empty;

        [Required(ErrorMessage = "Pickup / item location is required.")]
        [Display(Name = "Location")]
        public string Location { get; set; } = string.Empty;

        [Display(Name = "Product Image (JPG, PNG, WebP — max 5 MB)")]
        public IFormFile? ImageFile { get; set; }

        public string? ExistingImagePath { get; set; }

        public ProductStatus Status { get; set; } = ProductStatus.Available;

        public bool IgnoreDuplicateWarning { get; set; }

        public List<SelectListItem> Categories { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ListingType == ListingType.Sell && (!Price.HasValue || Price.Value <= 0))
            {
                yield return new ValidationResult(
                    "Price must be greater than 0 for Sell listings.",
                    new[] { nameof(Price) });
            }
        }
    }

    public class ProductListItemViewModel
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductType { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public ListingType ListingType { get; set; }
        public decimal? Price { get; set; }
        public int Quantity { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public ProductStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int PendingRequestsCount { get; set; }
        public int TotalRequestsCount { get; set; }
    }

    public class IndividualDashboardViewModel
    {
        public int TotalListings { get; set; }
        public int AvailableCount { get; set; }
        public int UnavailableCount { get; set; }
        public int WithdrawnCount { get; set; }
        public int PendingInterestCount { get; set; }

        public string? SearchTerm { get; set; }
        public ProductStatus? StatusFilter { get; set; }

        public List<ProductListItemViewModel> Listings { get; set; } = new();
    }

    public class ProductDetailsViewModel
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductType { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ListingType ListingType { get; set; }
        public decimal? Price { get; set; }
        public int Quantity { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public ProductStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        public int TotalRequestsCount { get; set; }
        public int PendingRequestsCount { get; set; }
        public int AcceptedRequestsCount { get; set; }
    }
}