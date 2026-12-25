using Microsoft.AspNetCore.Identity;

namespace ReUseConnect.Web.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public string? Location { get; set; }
    public bool IsActive { get; set; } = true;
}