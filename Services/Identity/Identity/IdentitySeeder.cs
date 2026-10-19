using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Identity.Domain;

namespace OnlineShop.Services.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { "Customer", "BackOffice", "Admin" })
        {
            if (await roles.RoleExistsAsync(role))
                continue;

            var result = await roles.CreateAsync(new IdentityRole<Guid>(role));
            if (!result.Succeeded)
                throw new InvalidOperationException($"Unable to seed identity role '{role}': {string.Join(", ", result.Errors.Select(x => x.Description))}");
        }

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var accounts = new[]
        {
            new SeedAccount("admin@onlineshop.local", "System Administrator", new[] { "Admin", "BackOffice" }),
            new SeedAccount("backoffice@onlineshop.local", "Back Office User", new[] { "BackOffice" }),
            new SeedAccount("customer@onlineshop.local", "Demo Customer", new[] { "Customer" })
        };

        foreach (var account in accounts)
        {
            var user = await users.FindByEmailAsync(account.Email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = account.Email,
                    Email = account.Email,
                    EmailConfirmed = true,
                    DisplayName = account.DisplayName,
                    IsActive = true
                };

                var result = await users.CreateAsync(user, "Aa@123456");
                if (!result.Succeeded)
                    throw new InvalidOperationException($"Unable to seed identity user '{account.Email}': {string.Join(", ", result.Errors.Select(x => x.Description))}");
            }

            foreach (var role in account.Roles)
                if (!await users.IsInRoleAsync(user, role))
                {
                    var result = await users.AddToRoleAsync(user, role);
                    if (!result.Succeeded)
                        throw new InvalidOperationException($"Unable to assign identity role '{role}' to user '{account.Email}': {string.Join(", ", result.Errors.Select(x => x.Description))}");
                }
        }
    }

    private sealed record SeedAccount(string Email, string DisplayName, string[] Roles);
}
