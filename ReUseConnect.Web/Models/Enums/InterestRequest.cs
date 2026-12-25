using System.ComponentModel.DataAnnotations;
using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Models;

public class InterestRequest
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string RequesterId { get; set; } = "";
    public ApplicationUser? Requester { get; set; }
    public string OwnerId { get; set; } = "";
    public ApplicationUser? Owner { get; set; }
    [Required, StringLength(1000)] public string Message { get; set; } = "";
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public bool OwnerApprovedContactShare { get; set; }
    public bool RequesterApprovedContactShare { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}