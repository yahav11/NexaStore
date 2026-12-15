using Microsoft.AspNetCore.Identity;

namespace NexaStore.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedRolesAsync(
            RoleManager<IdentityRole> roleManager)
        {
            string[] roles = { "Administrator", "Customer" };

            foreach (string role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create role: {role}");
                    }
                }
            }
        }

        public static async Task SeedAdminAsync(
            UserManager<IdentityUser> userManager,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            var email = configuration["AdminAccount:Email"];
            var password = configuration["AdminAccount:Password"];

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            var existingUser = await userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                if (!await userManager.IsInRoleAsync(
                    existingUser, "Administrator"))
                {
                    throw new InvalidOperationException(
                        "Admin email belongs to a non-admin account.");
                }

                return;
            }

            await using var transaction =
                await context.Database.BeginTransactionAsync();

            var admin = new IdentityUser
            {
                UserName = email,
                Email = email
            };

            var result = await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to create administrator account: " +
                    string.Join(", ", result.Errors.Select(e => e.Code)));
            }

            var roleResult = await userManager.AddToRoleAsync(
                admin, "Administrator");

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to assign administrator role.");
            }

            await transaction.CommitAsync();
        }
    }
}