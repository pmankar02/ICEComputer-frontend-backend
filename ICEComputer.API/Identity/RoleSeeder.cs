using Microsoft.AspNetCore.Identity;

namespace ICEComputer.API.Identity;

public static class RoleSeeder
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles =
        {
            RoleConstants.SuperAdmin,
            RoleConstants.AdminStaff,
            RoleConstants.Faculty,
            RoleConstants.Student
        };

        foreach (var role in roles)
        {
            bool roleExists = await roleManager.RoleExistsAsync(role);

            if (!roleExists)
            {
                await roleManager.CreateAsync(
                    new IdentityRole(role)
                );
            }
        }
    }
}