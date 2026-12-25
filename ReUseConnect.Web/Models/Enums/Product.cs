using System.ComponentModel.DataAnnotations;
using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Models;

public class Product
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string ProductName { get; set; } = "";
    [Required, StringLength(80)] public string ProductType { get; set; } = "";
    [Required, StringLength(1500)] public string Description { get; set; } = "";
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public string OwnerId { get; set; } = "";
    public ApplicationUser? Owner { get; set; }
    public ListingType ListingType { get; set; }
    public decimal? Price { get; set; }
    public int Quantity { get; set; } = 1;
    public string Condition { get; set; } = "Good";
    public string? ImagePath { get; set; }
    public string Location { get; set; } = "";
    public ProductStatus Status { get; set; } = ProductStatus.Available;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}