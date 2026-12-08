using System.Net;
using System.Net.Http.Json;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.2: one row per endpoint shape, one assertion per role. The point is not the happy path — it is
/// that an anonymous caller is refused with 401, and an authenticated caller who holds the wrong role
/// is refused with 403 instead of being quietly served by the fallback policy.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class AuthorizationMatrixTests
{
    public enum Policy
    {
        Public,
        AuthenticatedOnly,
        BackOffice,
        Warehouse,
        Customer,
        CustomerOrBackOffice,
        Cashier,
        AdminOnly
    }

    private static readonly Guid Any = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static TheoryData<string, string, string, Policy> Matrix()
    {
        var data = new TheoryData<string, string, string, Policy>();
        void Row(string method, string path, Policy policy) =>
            data.Add(method, path, $"{method} {path}", policy);

        // Public reads
        Row("GET", "/health/live", Policy.Public);
        Row("GET", "/api/catalog/products", Policy.Public);
        Row("GET", "/api/catalog/categories", Policy.Public);
        Row("GET", "/api/seo/sitemap.xml", Policy.Public);
        Row("GET", "/api/shipping/options?city=tehran&subtotal=0", Policy.Public);
        Row("GET", "/api/shipping/methods", Policy.Public);
        Row("GET", "/api/stories", Policy.Public);
        Row("GET", "/api/site-settings", Policy.Public);
        Row("POST", "/api/checkout/quote", Policy.Public);
        Row("POST", "/api/cart/quote", Policy.Public);

        // Identity
        Row("POST", "/api/auth/login", Policy.Public);
        Row("POST", "/api/auth/register", Policy.Public);
        Row("POST", "/api/auth/refresh", Policy.Public);
        Row("GET", "/api/auth/me", Policy.AuthenticatedOnly);
        Row("PUT", "/api/auth/me", Policy.AuthenticatedOnly);
        Row("POST", "/api/auth/change-password", Policy.AuthenticatedOnly);
        Row("GET", "/api/users", Policy.BackOffice);
        Row("POST", $"/api/admin/impersonate/{Any}", Policy.AdminOnly);

        // Address book is the shopper's own data
        Row("GET", "/api/addresses", Policy.Customer);
        Row("POST", "/api/addresses", Policy.Customer);
        Row("PUT", $"/api/addresses/{Any}", Policy.Customer);
        Row("DELETE", $"/api/addresses/{Any}", Policy.Customer);

        // Back-office catalogue
        Row("GET", "/api/admin/catalog/products", Policy.Warehouse);
        Row("GET", $"/api/admin/catalog/products/{Any}", Policy.BackOffice);
        Row("GET", "/api/admin/catalog/categories", Policy.BackOffice);
        Row("POST", "/api/catalog/products", Policy.BackOffice);
        Row("PUT", $"/api/catalog/products/{Any}", Policy.BackOffice);
        Row("PUT", $"/api/catalog/products/{Any}/admin", Policy.BackOffice);
        Row("PATCH", $"/api/catalog/products/{Any}/price", Policy.BackOffice);
        Row("POST", $"/api/catalog/products/{Any}/publish", Policy.BackOffice);
        Row("POST", $"/api/catalog/products/{Any}/archive", Policy.BackOffice);
        Row("POST", "/api/catalog/categories", Policy.BackOffice);
        Row("PUT", $"/api/catalog/categories/{Any}", Policy.BackOffice);
        Row("POST", "/api/admin/uploads/images", Policy.BackOffice);

        // Inventory is the warehouse keeper's screen
        Row("GET", "/api/inventory/balances", Policy.Warehouse);
        Row("GET", "/api/inventory/ledger", Policy.Warehouse);
        Row("POST", "/api/inventory/locations", Policy.Warehouse);
        Row("POST", "/api/inventory/adjustments", Policy.Warehouse);
        Row("POST", "/api/inventory/stocktakes", Policy.Warehouse);
        Row("GET", "/api/inventory/stocktakes", Policy.Warehouse);
        Row("POST", "/api/inventory/purchase-receipts", Policy.Warehouse);
        Row("GET", "/api/inventory/transfers", Policy.Warehouse);

        // Orders
        Row("GET", "/api/orders", Policy.CustomerOrBackOffice);
        Row("POST", "/api/orders", Policy.CustomerOrBackOffice);
        Row("GET", $"/api/orders/{Any}", Policy.CustomerOrBackOffice);
        Row("GET", $"/api/orders/{Any}/timeline", Policy.CustomerOrBackOffice);
        Row("PUT", $"/api/orders/{Any}/status", Policy.BackOffice);
        Row("POST", $"/api/orders/{Any}/ship", Policy.Warehouse);
        Row("POST", $"/api/orders/{Any}/cancel-lines", Policy.BackOffice);
        Row("POST", $"/api/orders/{Any}/notes", Policy.BackOffice);
        Row("GET", "/api/admin/reports/dashboard", Policy.BackOffice);
        Row("GET", "/api/checkout/options", Policy.CustomerOrBackOffice);
        Row("POST", "/api/checkout/orders", Policy.CustomerOrBackOffice);

        // Payments, refunds and accounting
        Row("POST", "/api/payments/channels", Policy.BackOffice);
        Row("GET", "/api/payments/refunds", Policy.BackOffice);
        Row("POST", "/api/payments/refunds", Policy.BackOffice);
        Row("POST", "/api/accounting/journal-entries", Policy.BackOffice);
        Row("GET", "/api/accounting/trial-balance", Policy.BackOffice);
        Row("GET", "/api/invoices", Policy.CustomerOrBackOffice);

        // Returns, coupons, loyalty
        Row("POST", "/api/returns", Policy.Customer);
        Row("GET", "/api/returns", Policy.Customer);
        Row("GET", "/api/admin/returns", Policy.BackOffice);
        Row("POST", $"/api/admin/returns/{Any}/approve", Policy.BackOffice);
        Row("GET", "/api/admin/coupons", Policy.AdminOnly);
        Row("POST", "/api/admin/coupons", Policy.AdminOnly);
        Row("PUT", $"/api/admin/coupons/{Any}", Policy.AdminOnly);
        Row("GET", $"/api/admin/coupons/{Any}/performance", Policy.AdminOnly);
        Row("GET", "/api/wallet", Policy.CustomerOrBackOffice);
        Row("GET", "/api/wallet/transactions", Policy.CustomerOrBackOffice);
        Row("GET", $"/api/admin/wallets/{Any}", Policy.BackOffice);
        Row("GET", "/api/loyalty", Policy.CustomerOrBackOffice);
        Row("GET", $"/api/admin/loyalty/{Any}", Policy.BackOffice);
        Row("GET", "/api/referrals/me", Policy.CustomerOrBackOffice);
        Row("POST", "/api/admin/gift-cards", Policy.BackOffice);
        Row("POST", "/api/gift-cards/redeem", Policy.CustomerOrBackOffice);

        // Content, settings, audit, privacy
        Row("GET", "/api/admin/content/pages", Policy.BackOffice);
        Row("POST", "/api/admin/content/pages", Policy.BackOffice);
        Row("GET", "/api/admin/stories", Policy.BackOffice);
        Row("GET", "/api/admin/contact/messages", Policy.BackOffice);
        Row("GET", "/api/admin/comments", Policy.BackOffice);
        Row("GET", "/api/admin/advertising/campaigns", Policy.BackOffice);
        Row("POST", "/api/admin/shipping/zones", Policy.BackOffice);
        Row("POST", "/api/admin/shipping/methods", Policy.BackOffice);
        Row("POST", "/api/admin/shipping/slots", Policy.BackOffice);
        Row("PUT", "/api/admin/site-settings", Policy.AdminOnly);
        Row("GET", "/api/admin/audit", Policy.AdminOnly);
        Row("GET", "/api/admin/customers", Policy.BackOffice);
        Row("POST", $"/api/admin/customers/{Any}/reveal", Policy.AdminOnly);
        Row("GET", $"/api/admin/customers/{Any}/export", Policy.AdminOnly);
        Row("GET", "/api/favorites", Policy.Customer);
        Row("GET", "/api/wishlist", Policy.Customer);
        Row("GET", "/api/pos/terminals", Policy.Cashier);
        return data;
    }

    private readonly ApiFixture _fixture;

    public AuthorizationMatrixTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Cashier_policy_allows_cashiers_and_refuses_customers_and_admin_only_routes()
    {
        var cashier = await _fixture.LoginAsync("cashier@onlineshop.local", backOfficeEndpoint: false);

        using var allowed = await cashier.GetAsync("/api/pos/terminals");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        using var customerDenied = await _fixture.Customer.GetAsync("/api/pos/terminals");
        Assert.Equal(HttpStatusCode.Forbidden, customerDenied.StatusCode);

        using var anonymousDenied = await _fixture.Anonymous.GetAsync("/api/pos/terminals");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousDenied.StatusCode);

        using var adminOnlyDenied = await cashier.GetAsync("/api/admin/audit");
        Assert.Equal(HttpStatusCode.Forbidden, adminOnlyDenied.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task Every_endpoint_enforces_its_policy(string method, string path, string name, Policy policy)
    {
        var anonymous = await Call(_fixture.Anonymous, method, path);
        // A challenge always carries WWW-Authenticate; an endpoint's own 401 (wrong password, expired
        // session) does not. That is how a public endpoint that answers 401 is told apart from one
        // that refused the caller for lack of a token.
        var challenged = (anonymous.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                         && anonymous.Headers.WwwAuthenticate.Any();
        if (policy == Policy.Public)
        {
            Assert.False(challenged, $"{name} is public but anonymous was challenged with " +
                                     $"{anonymous.StatusCode} {anonymous.Headers.WwwAuthenticate}.");
            Assert.NotEqual(HttpStatusCode.Forbidden, anonymous.StatusCode);
        }
        else
        {
            Assert.True(challenged,
                $"{name} must challenge an anonymous caller, got {(int)anonymous.StatusCode} " +
                $"{anonymous.StatusCode} with no WWW-Authenticate header.");
        }

        await AssertRole(_fixture.Customer, "Customer", method, path, name, policy);
        await AssertRole(_fixture.Warehouse, "Warehouse", method, path, name, policy);
        await AssertRole(_fixture.BackOffice, "BackOffice", method, path, name, policy);
        await AssertRole(_fixture.Admin, "Admin", method, path, name, policy);
    }

    private static async Task AssertRole(Session session, string role, string method, string path, string name,
        Policy policy)
    {
        var allowed = policy switch
        {
            Policy.Public => true,
            Policy.AuthenticatedOnly => true,
            Policy.BackOffice => role is "Admin" or "BackOffice",
            Policy.Warehouse => role is "Admin" or "BackOffice" or "Warehouse",
            Policy.Customer => role is "Customer",
            Policy.CustomerOrBackOffice => role is "Customer" or "Admin" or "BackOffice",
            Policy.Cashier => role is "Admin" or "BackOffice",
            Policy.AdminOnly => role is "Admin",
            _ => false
        };

        var response = await Call(session, method, path);
        var refused = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
        // A public endpoint may answer 401 for an expired token or a wrong password — that is the
        // handler's own answer, not a policy refusal. Only 403 would be a policy mistake here.
        if (policy == Policy.Public)
        {
            Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
            return;
        }

        if (allowed)
            Assert.False(refused,
                $"{name} must serve {role}, got {(int)response.StatusCode}: " +
                $"{await response.Content.ReadAsStringAsync()}");
        else
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden,
                $"{name} must refuse {role} with 403, got {(int)response.StatusCode}");
    }

    private static Task<HttpResponseMessage> Call(Session session, string method, string path) =>
        session.SendAsync(new HttpMethod(method), path, Body(method, path),
            method is "POST" ? Guid.NewGuid().ToString("N") : null);

    /// <summary>
    /// An upload endpoint refuses a JSON body with 415 before the handler can decide anything, so the
    /// probe sends the multipart shape those endpoints expect; the answer then depends only on the role.
    /// </summary>
    private static HttpContent? Body(string method, string path)
    {
        if (method is not ("POST" or "PUT" or "PATCH")) return null;
        if (!path.Contains("/uploads/", StringComparison.OrdinalIgnoreCase)) return JsonContent.Create(new { });

        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 10]);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "probe.png");
        return content;
    }
}
