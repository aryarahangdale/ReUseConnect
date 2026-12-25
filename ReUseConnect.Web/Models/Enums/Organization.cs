using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Models;

public class Organization
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public string OrganizationName { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string Address { get; set; } = "";
    public string? DocumentPath { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
}