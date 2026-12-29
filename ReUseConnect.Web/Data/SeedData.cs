using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var env = scope.ServiceProvider.GetService<IHostEnvironment>();

        // Apply any missing EF Core migrations automatically on startup
        await db.Database.MigrateAsync();

        // 1. Seed Roles
        foreach (var roleName in new[] { "Individual", "NGO", "Admin" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Seed Categories
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "Medical Equipment", IsActive = true },
                new Category { Name = "Furniture", IsActive = true },
                new Category { Name = "Electronics", IsActive = true },
                new Category { Name = "Clothing", IsActive = true },
                new Category { Name = "Books & Education", IsActive = true },
                new Category { Name = "Household Items", IsActive = true },
                new Category { Name = "Others", IsActive = true });
            await db.SaveChangesAsync();
        }

        // Only seed demo accounts & sample data in Development
        if (env != null && !env.IsDevelopment())
            return;

        // 3. Seed Shared Demo Users (with demo phone numbers)
        await EnsureUserAsync(
            userManager,
            email: "Khushii@gmail.com",
            password: "Pass@1234",
            fullName: "Khushi Rajput",
            location: "Central Office",
            phoneNumber: "9876543210",
            role: "Admin");

        var individualUser = await EnsureUserAsync(
            userManager,
            email: "Arya@gmail.com",
            password: "Pass@1234",
            fullName: "Arya Rahangdale",
            location: "Sector 4, Main Road",
            phoneNumber: "9876543211",
            role: "Individual");

        var verifiedNgoUser = await EnsureUserAsync(
            userManager,
            email: "Anushree@gmail.com",
            password: "Pass@1234",
            fullName: "Hope Care Foundation",
            location: "Civil Lines",
            phoneNumber: "9876543212",
            role: "NGO");

        var pendingNgoUser = await EnsureUserAsync(
            userManager,
            email: "Bhagyashree@gmail.com",
            password: "Pass@1234",
            fullName: "GreenBridge Trust",
            location: "Station Road",
            phoneNumber: "9876543213",
            role: "NGO");

        // 4. Seed Demo NGO Organization Records
        if (!await db.Organizations.AnyAsync(o => o.UserId == verifiedNgoUser.Id))
        {
            db.Organizations.Add(new Organization
            {
                UserId = verifiedNgoUser.Id,
                OrganizationName = "Hope Care Foundation",
                RegistrationNumber = "NGO-DEMO-1001",
                Address = "12 Civil Lines, Main Avenue",
                DocumentPath = string.Empty,
                VerificationStatus = VerificationStatus.Verified
            });
        }

        if (!await db.Organizations.AnyAsync(o => o.UserId == pendingNgoUser.Id))
        {
            db.Organizations.Add(new Organization
            {
                UserId = pendingNgoUser.Id,
                OrganizationName = "GreenBridge Trust",
                RegistrationNumber = "NGO-DEMO-1002",
                Address = "45 Station Road, Block B",
                DocumentPath = string.Empty,
                VerificationStatus = VerificationStatus.Pending
            });
        }

        await db.SaveChangesAsync();

        // 5. Seed Sample Listings (only if Products table is empty)
        if (!await db.Products.AnyAsync())
        {
            var categories = await db.Categories
                .AsNoTracking()
                .ToDictionaryAsync(c => c.Name, c => c.Id);

            if (categories.Count > 0)
            {
                var fallbackId = categories.Values.First();
                int CatId(string name) => categories.TryGetValue(name, out var id) ? id : fallbackId;

                db.Products.AddRange(
                    new Product
                    {
                        ProductName = "Study Desk Chair",
                        ProductType = "Chair",
                        CategoryId = CatId("Furniture"),
                        Description = "Sturdy wooden study chair in good condition, minor scuffs on the armrests.",
                        OwnerId = individualUser.Id,
                        ListingType = ListingType.Sell,
                        Price = 1200.00m,
                        Quantity = 1,
                        Condition = "Good",
                        Location = "Sector 4, Main Road",
                        ImagePath = string.Empty,
                        Status = ProductStatus.Available,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Product
                    {
                        ProductName = "Class 12 Science Textbooks",
                        ProductType = "Books",
                        CategoryId = CatId("Books & Education"),
                        Description = "Complete Physics, Chemistry, and Maths textbook bundle ready for student reuse.",
                        OwnerId = individualUser.Id,
                        ListingType = ListingType.Donate,
                        Price = null,
                        Quantity = 6,
                        Condition = "Like New",
                        Location = "Sector 4, Main Road",
                        ImagePath = string.Empty,
                        Status = ProductStatus.Available,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Product
                    {
                        ProductName = "Manual Wheelchair",
                        ProductType = "Mobility Aid",
                        CategoryId = CatId("Medical Equipment"),
                        Description = "Foldable manual wheelchair, brakes and tires checked recently.",
                        OwnerId = individualUser.Id,
                        ListingType = ListingType.Donate,
                        Price = null,
                        Quantity = 1,
                        Condition = "Good",
                        Location = "Sector 4, Main Road",
                        ImagePath = string.Empty,
                        Status = ProductStatus.Available,
                        CreatedAt = DateTime.UtcNow
                    });

                await db.SaveChangesAsync();
            }
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string location,
        string phoneNumber,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                Location = location,
                PhoneNumber = phoneNumber,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed user '{email}': {errors}");
            }
        }
        else if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            user.PhoneNumber = phoneNumber;
            await userManager.UpdateAsync(user);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}