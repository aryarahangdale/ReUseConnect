using Microsoft.AspNetCore.Identity;
using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        foreach (var name in new[] { "Individual", "NGO", "Admin" })
        {
            if (!await roles.RoleExistsAsync(name))
                await roles.CreateAsync(new IdentityRole(name));
        }

        if (!db.Categories.Any())
        {
            db.Categories.AddRange(
                new Category { Name = "Medical Equipment" },
                new Category { Name = "Furniture" },
                new Category { Name = "Electronics" },
                new Category { Name = "Clothing" },
                new Category { Name = "Books & Education" },
                new Category { Name = "Household Items" },
                new Category { Name = "Others" });
            await db.SaveChangesAsync();
        }
    }
}