using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Models;

namespace StudentManagement.Data;

public static class DbSeeder
{
    public static readonly string[] RoleNames = ["Admin", "Faculty", "Student"];

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        if (!await context.Departments.AnyAsync())
        {
            context.Departments.AddRange(
                new Department { Code = "CSE", Name = "Computer Science & Engineering" },
                new Department { Code = "ECE", Name = "Electronics & Communication Engineering" },
                new Department { Code = "ME", Name = "Mechanical Engineering" },
                new Department { Code = "CE", Name = "Civil Engineering" });
            await context.SaveChangesAsync();
        }

        foreach (var roleName in RoleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create role '{roleName}': " +
                        string.Join(", ", roleResult.Errors.Select(error => error.Description)));
                }
            }
        }

        var adminEmail = configuration["AdminUser:Email"];
        var adminPassword = configuration["AdminUser:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning(
                "Admin account was not seeded. Configure AdminUser:Email and AdminUser:Password using environment variables or development user secrets.");
            return;
        }

        var normalizedEmail = adminEmail.Trim();
        var adminUser = await userManager.FindByEmailAsync(normalizedEmail);

        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                FullName = "System Administrator",
                EmailConfirmed = true,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create the initial administrator account: " +
                    string.Join(", ", createResult.Errors.Select(error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(adminUser, "Admin");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign the Admin role: " +
                    string.Join(", ", roleResult.Errors.Select(error => error.Description)));
            }
        }

        logger.LogInformation("Database migration and role seeding completed.");
    }
}
