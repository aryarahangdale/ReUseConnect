using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Areas.Identity.Pages.Account;

public class LogoutModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtTokenService _jwtTokenService;

    public LogoutModel(SignInManager<ApplicationUser> signInManager, JwtTokenService jwtTokenService)
    {
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<IActionResult> OnPost(string? returnUrl = null)
    {
        await _signInManager.SignOutAsync();
        Response.Cookies.Delete(
            JwtTokenService.CookieName,
            _jwtTokenService.BuildDeleteCookieOptions(Request.IsHttps));
        Response.Cookies.Delete(".AspNetCore.Identity.Application");

        if (returnUrl != null && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return LocalRedirect("/");
    }
}