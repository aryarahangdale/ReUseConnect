using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private static readonly string[] AllowedRoles = ["Individual", "NGO"];

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly JwtTokenService _jwtTokenService;
    private readonly ILogger<RegisterModel> _logger;

    public RegisterModel(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        JwtTokenService jwtTokenService,
        ILogger<RegisterModel> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string ReturnUrl { get; set; } = string.Empty;

    public class InputModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 120 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Account type is required.")]
        [Display(Name = "Account Type")]
        public string AccountType { get; set; } = "Individual";

        [StringLength(120, ErrorMessage = "Location cannot exceed 120 characters.")]
        [Display(Name = "Location")]
        public string? Location { get; set; }

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Enter a valid phone number.")]
        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 100 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public Task OnGetAsync(string? returnUrl = null)
    {
        ReturnUrl = string.IsNullOrEmpty(returnUrl) ? Url.Content("~/") : returnUrl;
        return Task.CompletedTask;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        // Strictly prevent self-registration as Admin
        if (!AllowedRoles.Contains(Input.AccountType))
        {
            ModelState.AddModelError("Input.AccountType", "Please select either Individual or NGO.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            PhoneNumber = Input.PhoneNumber.Trim(),
            FullName = Input.FullName.Trim(),
            Location = string.IsNullOrWhiteSpace(Input.Location) ? string.Empty : Input.Location.Trim(),
            IsActive = true
        };

        // UserManager automatically hashes the password using BCryptPasswordHasher
        var result = await _userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        if (!await _roleManager.RoleExistsAsync(Input.AccountType))
        {
            await _roleManager.CreateAsync(new IdentityRole(Input.AccountType));
        }

        await _userManager.AddToRoleAsync(user, Input.AccountType);
        _logger.LogInformation("New account {Email} created with role {Role}.", user.Email, Input.AccountType);

        var roles = await _userManager.GetRolesAsync(user);
        var jwt = _jwtTokenService.GenerateToken(user, roles);

        Response.Cookies.Delete(".AspNetCore.Identity.Application");
        Response.Cookies.Append(
            JwtTokenService.CookieName,
            jwt.Token,
            _jwtTokenService.BuildCookieOptions(jwt.ExpiresAtUtc, Request.IsHttps));

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : LocalRedirect("~/");
    }
}