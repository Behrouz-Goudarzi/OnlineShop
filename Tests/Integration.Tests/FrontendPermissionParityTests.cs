using System.Text.RegularExpressions;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.2: the back-office hides what the API would refuse. If the two lists drift apart the UI either
/// shows a button that always fails or hides one that would have worked, so the parity is asserted
/// against the source of both sides rather than reviewed by eye.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class FrontendPermissionParityTests
{
    [Fact]
    public void The_react_role_helpers_mirror_the_api_policies()
    {
        var root = RepositoryRoot();
        var apiPolicies = ParseApiPolicies(
            File.ReadAllText(Path.Combine(root, "Services", "Identity", "Identity", "IdentityRegistration.cs")));
        var permissions = File.ReadAllText(
            Path.Combine(root, "Presentations", "backoffice.react", "src", "auth", "permissions.ts"));

        Assert.Equal(Set("Admin", "BackOffice"), apiPolicies["BackOffice"]);
        Assert.Equal(Set("Admin", "BackOffice", "Warehouse"), apiPolicies["Warehouse"]);
        Assert.Equal(Set("Admin", "BackOffice", "Cashier", "Supervisor"), apiPolicies["Cashier"]);
        Assert.Equal(Set("Admin", "Supervisor"), apiPolicies["Supervisor"]);
        Assert.Equal(Set("Admin"), apiPolicies["AdminOnly"]);

        Assert.Equal(apiPolicies["BackOffice"], RolesIn(permissions, "canUseBackOffice"));
        Assert.Equal(apiPolicies["Warehouse"], RolesIn(permissions, "canUseWarehouse"));
        Assert.Equal(apiPolicies["Cashier"], RolesIn(permissions, "canUseCashier"));

        // The role names themselves must be spelled the same on both sides.
        foreach (var role in apiPolicies["Warehouse"])
            Assert.Contains($"'{role}'", permissions);
    }

    [Fact]
    public void The_react_shell_lets_a_warehouse_keeper_in_and_keeps_the_office_sections_behind_the_backoffice_policy()
    {
        var root = RepositoryRoot();
        var app = Path.Combine(root, "Presentations", "backoffice.react", "src");

        // The panel admits warehouse and cashier staff while office-only sections keep their own gate.
        var authProvider = File.ReadAllText(Path.Combine(app, "auth", "AuthProvider.tsx"));
        Assert.Contains("canAccessOperationalPanel(me)", authProvider);
        Assert.DoesNotContain("canUseBackOffice(me)", authProvider);
        var permissions = File.ReadAllText(Path.Combine(app, "auth", "permissions.ts"));
        Assert.Contains("return canUseWarehouse(user) || canUseCashier(user)", permissions);

        // The office sections (dashboard, orders, reports) ask for the back-office role only.
        var layout = File.ReadAllText(Path.Combine(app, "app", "layout", "AdminLayout.tsx"));
        Assert.Contains("canUseBackOffice(user)", layout);
    }

    private static HashSet<string> Set(params string[] roles) => new(roles, StringComparer.Ordinal);

    private static Dictionary<string, HashSet<string>> ParseApiPolicies(string source)
    {
        var pattern = new Regex(
            @"AddPolicy\(\s*""(?<name>[A-Za-z]+)""\s*,\s*policy\s*=>\s*policy\s*\.RequireRole\((?<roles>[^)]*)\)",
            RegexOptions.Singleline);
        var policies = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (Match match in pattern.Matches(source))
        {
            var roles = Regex.Matches(match.Groups["roles"].Value, "\"(?<role>[A-Za-z]+)\"")
                .Select(role => role.Groups["role"].Value)
                .ToHashSet(StringComparer.Ordinal);
            policies[match.Groups["name"].Value] = roles;
        }

        Assert.True(policies.Count >= 4,
            $"could not read the API policies out of IdentityRegistration.cs (found {policies.Count})");
        return policies;
    }

    private static HashSet<string> RolesIn(string permissionsTs, string functionName)
    {
        var pattern = new Regex(
            $@"function\s+{functionName}\s*\([^)]*\)[^{{]*\{{\s*return\s+hasAnyRole\([^,]+,\s*\[(?<roles>[^\]]*)\]",
            RegexOptions.Singleline);
        var match = pattern.Match(permissionsTs);
        Assert.True(match.Success, $"could not read {functionName} out of permissions.ts");

        var roles = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match role in Regex.Matches(match.Groups["roles"].Value, @"Roles\.(?<name>[A-Za-z]+)"))
        {
            var constant = role.Groups["name"].Value;
            var declared = new Regex($@"{constant}:\s*'(?<role>[A-Za-z]+)'").Match(permissionsTs);
            Assert.True(declared.Success, $"permissions.ts does not declare the role constant {constant}");
            roles.Add(declared.Groups["role"].Value);
        }

        Assert.NotEmpty(roles);
        return roles;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "OnlineShop.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
