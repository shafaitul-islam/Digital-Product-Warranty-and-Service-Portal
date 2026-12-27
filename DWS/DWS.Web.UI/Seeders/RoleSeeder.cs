// Purpose: Creates app roles and securely bootstraps or resets the first admin.

using System;
using System.Linq;
using System.Threading.Tasks;
using DWS.Framework.Constants;
using DWS.Entities.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DWS.Web.UI.Seeders;

// Creates the default application roles in the database.
public static class RoleSeeder
{
    // Checks and creates the required roles when the application starts.
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("RoleSeeder");

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<int>>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();

        string[] roles =
        {
            UserRoles.Admin,
            UserRoles.Customer,
            UserRoles.ServiceStaff
        };

        foreach (var roleName in roles)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var roleResult = await roleManager.CreateAsync(
                new IdentityRole<int>(roleName));

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    roleResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Failed to create role '{roleName}': {errors}");
            }
        }

        // Optional one-time bootstrap/reset. Keep these values only in protected
        // hosting environment variables and remove them after the next startup.
        var adminEmail = configuration["AdminBootstrap:Email"]?.Trim();
        var adminPassword = configuration["AdminBootstrap:Password"];
        var adminFullName = configuration["AdminBootstrap:FullName"]?.Trim();
        var resetExistingPassword = configuration.GetValue<bool>(
            "AdminBootstrap:ResetExistingPassword");

        var bootstrapRequested =
            !string.IsNullOrWhiteSpace(adminEmail) ||
            !string.IsNullOrWhiteSpace(adminPassword) ||
            !string.IsNullOrWhiteSpace(adminFullName) ||
            resetExistingPassword;

        if (!bootstrapRequested)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminPassword) ||
            string.IsNullOrWhiteSpace(adminFullName))
        {
            logger.LogError(
                "Admin bootstrap was requested but one or more required settings are missing. No admin password was changed.");
            return;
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
                var errors = string.Join(
                    ", ",
                    createResult.Errors.Select(error => error.Description));

                // A bad temporary password must not take the whole website down.
                logger.LogError(
                    "Could not create the bootstrap administrator: {Errors}. The website will continue starting.",
                    errors);
                return;
            }

            logger.LogInformation(
                "Bootstrap administrator account was created for {AdminEmail}.",
                adminEmail);
        }
        else if (resetExistingPassword)
        {
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(admin);
            var resetResult = await userManager.ResetPasswordAsync(
                admin,
                resetToken,
                adminPassword);

            if (!resetResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    resetResult.Errors.Select(error => error.Description));

                // Do not expose the password or take the website offline.
                logger.LogError(
                    "Could not reset the configured administrator password: {Errors}. The website will continue starting.",
                    errors);
            }
            else
            {
                logger.LogInformation(
                    "Password reset completed for the configured administrator account {AdminEmail}.",
                    adminEmail);
            }
        }

        if (!admin.IsActive)
        {
            admin.IsActive = true;
            var updateResult = await userManager.UpdateAsync(admin);

            if (!updateResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    updateResult.Errors.Select(error => error.Description));

                logger.LogError(
                    "Could not activate the configured administrator account: {Errors}.",
                    errors);
            }
        }

        if (!await userManager.IsInRoleAsync(admin, UserRoles.Admin))
        {
            var addRoleResult = await userManager.AddToRoleAsync(admin, UserRoles.Admin);

            if (!addRoleResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    addRoleResult.Errors.Select(error => error.Description));

                logger.LogError(
                    "Could not assign the Admin role to the configured account: {Errors}.",
                    errors);
                return;
            }
        }
    }
}
