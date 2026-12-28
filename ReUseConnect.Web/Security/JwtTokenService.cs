using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;
using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Services;

public record JwtTokenResult(string Token, DateTime ExpiresAtUtc);

public class JwtTokenService
{
    public const string CookieName = "JWT_TOKEN";
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public JwtTokenResult GenerateToken(ApplicationUser user, IList<string> roles)
    {
        var key = _config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is missing in configuration.");
        var issuer = _config["Jwt:Issuer"] ?? "ReUseConnect.Web";
        var audience = _config["Jwt:Audience"] ?? "ReUseConnect.Client";
        var expiryMinutes = int.TryParse(_config["Jwt:ExpiryMinutes"], out var m) && m > 0 ? m : 120;

        var expiresAtUtc = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.UniqueName, user.Email ?? user.UserName ?? user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("fullName", user.FullName ?? string.Empty)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim("role", role));
        }

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        return new JwtTokenResult(tokenString, expiresAtUtc);
    }

    public CookieOptions BuildCookieOptions(DateTime expiresAtUtc, bool isHttps) => new()
    {
        HttpOnly = true,
        Secure = isHttps,
        SameSite = SameSiteMode.Lax,
        Expires = expiresAtUtc,
        Path = "/"
    };

    public CookieOptions BuildDeleteCookieOptions(bool isHttps) => new()
    {
        HttpOnly = true,
        Secure = isHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/"
    };
}