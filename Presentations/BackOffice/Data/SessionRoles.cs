using System.Text;
using System.Text.Json;
using OnlineShop.Storefront.Application.State;

namespace BackOffice.Data;

/// <summary>Reads the role claims from the access token so the panel can show the right workspace.</summary>
public sealed class SessionRoles(AuthSession session)
{
    public const string Warehouse = "Warehouse";
    public const string BackOffice = "BackOffice";
    public const string Admin = "Admin";

    public IReadOnlyList<string> Roles => Read(session.AccessToken);

    /// <summary>A warehouse keeper sees only the stock workspace; staff and admins see everything.</summary>
    public bool IsWarehouseOnly =>
        Roles.Contains(Warehouse) && !Roles.Contains(BackOffice) && !Roles.Contains(Admin);

    public string DisplayRole => IsWarehouseOnly ? "انباردار" : Roles.Contains(Admin) ? "مدیر سیستم" : "کارشناس فروش";

    private static IReadOnlyList<string> Read(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken)) return [];
        var parts = accessToken.Split('.');
        if (parts.Length < 2) return [];
        try
        {
            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            var roles = new List<string>();
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!property.Name.EndsWith("role", StringComparison.OrdinalIgnoreCase)) continue;
                if (property.Value.ValueKind == JsonValueKind.Array)
                    roles.AddRange(property.Value.EnumerateArray().Select(item => item.ToString()));
                else
                    roles.Add(property.Value.ToString());
            }
            return roles;
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return [];
        }
    }
}
