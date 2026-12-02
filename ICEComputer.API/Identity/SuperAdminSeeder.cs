using ICEComputer.API.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Identity;

public static class SuperAdminSeeder
{
    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        string mobile = configuration["SuperAdmin:Mobile"]
            ?? throw new InvalidOperationException(
                "SuperAdmin mobile is missing.");

        string password = configuration["SuperAdmin:Password"]
            ?? throw new InvalidOperationException(
                "SuperAdmin password is missing.");

        string fullName = configuration["SuperAdmin:FullName"]
            ?? "ICE Computer Super Admin";

        var existingUser = await userManager.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == mobile);

        if (existingUser != null)
        {
            if (!await userManager.IsInRoleAsync(
                existingUser, RoleConstants.SuperAdmin))
            {
                await userManager.AddToRoleAsync(
                    existingUser, RoleConstants.SuperAdmin);
            }

            return;
        }

        var user = new ApplicationUser
        {
            UserName = mobile,
            PhoneNumber = mobile,
            FullName = fullName,
            PhoneNumberConfirmed = true,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            throw new Exception(
                string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        var roleResult = await userManager.AddToRoleAsync(
            user, RoleConstants.SuperAdmin);

        if (!roleResult.Succeeded)
        {
            throw new Exception(
                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }
    }
}