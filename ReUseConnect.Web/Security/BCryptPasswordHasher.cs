using Microsoft.AspNetCore.Identity;
using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Security;

public class BCryptPasswordHasher : IPasswordHasher<ApplicationUser>
{
    private const int WorkFactor = 11;
    private readonly PasswordHasher<ApplicationUser> _legacyHasher = new();

    public string HashPassword(ApplicationUser user, string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor: WorkFactor);
    }

    public PasswordVerificationResult VerifyHashedPassword(
        ApplicationUser user,
        string hashedPassword,
        string providedPassword)
    {
        if (string.IsNullOrWhiteSpace(hashedPassword) || string.IsNullOrWhiteSpace(providedPassword))
            return PasswordVerificationResult.Failed;

        if (hashedPassword.StartsWith("$2a$") ||
            hashedPassword.StartsWith("$2b$") ||
            hashedPassword.StartsWith("$2y$"))
        {
            try
            {
                return BCrypt.Net.BCrypt.Verify(providedPassword, hashedPassword)
                    ? PasswordVerificationResult.Success
                    : PasswordVerificationResult.Failed;
            }
            catch (BCrypt.Net.SaltParseException)
            {
                return PasswordVerificationResult.Failed;
            }
        }

        // Upgrades any older PBKDF2 demo hashes to BCrypt on next successful login
        var legacyResult = _legacyHasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
        return legacyResult == PasswordVerificationResult.Failed
            ? PasswordVerificationResult.Failed
            : PasswordVerificationResult.SuccessRehashNeeded;
    }
}