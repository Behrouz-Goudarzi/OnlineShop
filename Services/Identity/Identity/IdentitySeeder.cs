using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Identity.Domain;

namespace OnlineShop.Services.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { "Customer", "BackOffice", "Warehouse", "Cashier", "Supervisor", "Admin" })
        {
            if (await roles.RoleExistsAsync(role))
                continue;

            var result = await roles.CreateAsync(new IdentityRole<Guid>(role));
            if (!result.Succeeded)
                throw new InvalidOperationException($"Unable to seed identity role '{role}': {string.Join(", ", result.Errors.Select(x => x.Description))}");
        }

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();

        // کاربر ادمین واقعی پروداکشن: با Seed:Admin:Email و Seed:Admin:Password تأمین می‌شود.
        var adminEmail = configuration["Seed:Admin:Email"];
        var adminPassword = configuration["Seed:Admin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            await EnsureUserAsync(users, adminEmail, "System Administrator", adminPassword, new[] { "Admin", "BackOffice" });

        // کاربران دموی توسعه: فقط وقتی Seed:CreateDemoUsers فعال باشد (پیش‌فرض در Development).
        var createDemoUsers = configuration.GetValue("Seed:CreateDemoUsers", false);
        if (!createDemoUsers)
            return;

        var demoAccounts = new[]
        {
            new SeedAccount("admin@onlineshop.local", "System Administrator", new[] { "Admin", "BackOffice" }),
            new SeedAccount("backoffice@onlineshop.local", "Back Office User", new[] { "BackOffice" }),
            new SeedAccount("warehouse@onlineshop.local", "Warehouse Keeper", new[] { "Warehouse" }),
            new SeedAccount("cashier@onlineshop.local", "Cashier", new[] { "Cashier" }),
            new SeedAccount("supervisor@onlineshop.local", "Store Supervisor", new[] { "Supervisor" }),
            new SeedAccount("customer@onlineshop.local", "Demo Customer", new[] { "Customer" })
        };

        foreach (var account in demoAccounts)
            await EnsureUserAsync(users, account.Email, account.DisplayName, "Aa@123456", account.Roles);
    }

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> users, string email, string displayName, string password, string[] roles)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName,
                IsActive = true,
                LockoutEnabled = true
            };

            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Unable to seed identity user '{email}': {string.Join(", ", result.Errors.Select(x => x.Description))}");
        }
        else if (!user.LockoutEnabled)
        {
            user.LockoutEnabled = true;
            await users.UpdateAsync(user);
        }

        foreach (var role in roles)
            if (!await users.IsInRoleAsync(user, role))
            {
                var result = await users.AddToRoleAsync(user, role);
                if (!result.Succeeded)
                    throw new InvalidOperationException($"Unable to assign identity role '{role}' to user '{email}': {string.Join(", ", result.Errors.Select(x => x.Description))}");
            }
    }

    private sealed record SeedAccount(string Email, string DisplayName, string[] Roles);
}
