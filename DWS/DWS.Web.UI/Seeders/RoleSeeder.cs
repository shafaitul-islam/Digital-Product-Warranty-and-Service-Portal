// Purpose: Creates the app roles and can add the first admin from safe settings.

using System;
using System.Linq;
using System.Threading.Tasks;
using DWS.Framework.Constants;
using DWS.Entities.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace DWS.Web.UI.Seeders;

// Creates the default application roles in the database.
public static class RoleSeeder
{
    // Checks and creates the required roles when the application starts.
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        // Creates a separate dependency injection scope.
        using var scope = serviceProvider.CreateScope();

        // Gets the role manager from the dependency injection container.
        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<int>>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();

        // Defines all roles required by the application.
        string[] roles =
        {
            UserRoles.Admin,
            UserRoles.Customer,
            UserRoles.ServiceStaff
        };

        // Checks each role and creates it only if it does not exist.
        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                // Creates a new role in the database.
                var result = await roleManager.CreateAsync(
                    new IdentityRole<int>(roleName));

                // Stops application startup if role creation fails.
                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        ", ",
                        result.Errors.Select(error => error.Description));

                    throw new InvalidOperationException(
                        $"Failed to create role '{roleName}': {errors}");
                }
            }
        }

        // Optional secure bootstrap: configured only through User Secrets or
        // protected environment variables, never through public registration.
        var adminEmail = configuration["AdminBootstrap:Email"]?.Trim();
        var adminPassword = configuration["AdminBootstrap:Password"];
        var adminFullName = configuration["AdminBootstrap:FullName"]?.Trim();

        var bootstrapRequested = !string.IsNullOrWhiteSpace(adminEmail)
            || !string.IsNullOrWhiteSpace(adminPassword)
            || !string.IsNullOrWhiteSpace(adminFullName);

        if (bootstrapRequested)
        {
            if (string.IsNullOrWhiteSpace(adminEmail)
                || string.IsNullOrWhiteSpace(adminPassword)
                || string.IsNullOrWhiteSpace(adminFullName))
            {
                throw new InvalidOperationException(
                    "Admin bootstrap requires AdminBootstrap:Email, AdminBootstrap:Password and AdminBootstrap:FullName.");
            }

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var admin = await userManager.FindByEmailAsync(adminEmail);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = adminFullName,
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(admin, adminPassword);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ",
                        createResult.Errors.Select(error => error.Description));
                    throw new InvalidOperationException(
                        $"Failed to create bootstrap administrator: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(admin, UserRoles.Admin))
            {
                var roleResult = await userManager.AddToRoleAsync(admin, UserRoles.Admin);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ",
                        roleResult.Errors.Select(error => error.Description));
                    throw new InvalidOperationException(
                        $"Failed to assign the Admin role to the configured bootstrap account: {errors}");
                }
            }
        }
    }
}
