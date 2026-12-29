using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Models;

public class OrganizationFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Organization name is required.")]
    [StringLength(150)]
    [Display(Name = "Organization / NGO Name")]
    public string OrganizationName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Registration number is required.")]
    [StringLength(100)]
    [Display(Name = "Registration Number")]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(300)]
    [Display(Name = "Office Address")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Verification Document (PDF / JPG / PNG)")]
    public IFormFile? VerificationDocument { get; set; }

    public string? ExistingDocumentPath { get; set; }
    public VerificationStatus? VerificationStatus { get; set; }
}

public class MarketplaceIndexViewModel
{
    public string? SearchTerm { get; set; }
    public int? CategoryId { get; set; }
    public ListingType? ListingType { get; set; }
    public string? Location { get; set; }
    public decimal? MaxPrice { get; set; }
    public string SortBy { get; set; } = "newest";

    public bool HasOrganizationProfile { get; set; }
    public bool IsVerifiedNgo { get; set; }
    public VerificationStatus? OrganizationStatus { get; set; }

    public List<Category> Categories { get; set; } = new();
    public List<Product> Products { get; set; } = new();
}

public class MarketplaceDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public string CategoryName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;

    public bool IsOwner { get; set; }
    public bool HasOrganizationProfile { get; set; }
    public bool IsVerifiedNgo { get; set; }
    public VerificationStatus? OrganizationStatus { get; set; }

    public InterestRequest? ExistingRequest { get; set; }
}

public class InterestRequestRowViewModel
{
    public int RequestId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImagePath { get; set; }
    public ListingType ListingType { get; set; }
    public decimal? Price { get; set; }

    public string OtherPartyName { get; set; } = string.Empty;
    public RequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool IsIncoming { get; set; }
    public bool OwnerApprovedContactShare { get; set; }
    public bool RequesterApprovedContactShare { get; set; }

    public bool BothApprovedContact => OwnerApprovedContactShare && RequesterApprovedContactShare;
    public string? OtherPartyEmail { get; set; }
    public string? OtherPartyPhone { get; set; }
}