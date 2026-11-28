using System.Net;
using System.Text.Json;

namespace OnlineShop.Integration.Tests.Infrastructure;

/// <summary>
/// Builds the smallest catalogue a checkout needs. Every helper asserts its own preconditions, so a
/// failing setup reports the server's reason instead of surfacing later as an unrelated 409.
/// </summary>
public static class TestData
{
    public static string Code(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..24].ToUpperInvariant();

    public static async Task<Guid> CreateLocationAsync(Session warehouse)
    {
        var response = await warehouse.PostJsonAsync("/api/inventory/locations",
            new { name = $"انبار تست {Guid.NewGuid():N}"[..20], kind = "Warehouse" });
        await response.ExpectAsync(HttpStatusCode.Created, "create stock location");
        var body = await response.JsonAsync();
        return body.GetProperty("value").GetGuid();
    }

    public static async Task<Guid> CreateCategoryAsync(Session staff)
    {
        var response = await staff.PostJsonAsync("/api/catalog/categories",
            new { name = $"دستهٔ تست {Guid.NewGuid():N}"[..24], slug = $"test-{Guid.NewGuid():N}", icon = "package" });
        await response.ExpectAsync(HttpStatusCode.Created, "create category");
        var body = await response.JsonAsync();
        return body.GetProperty("value").GetGuid();
    }

    /// <summary>Creates a published product with the given price and the given stock on hand.</summary>
    public static async Task<Guid> CreateSellableProductAsync(Session staff, Session stockkeeper, Guid locationId,
        decimal price, decimal stock, string salesUnit = "Piece", decimal minimum = 1, decimal increment = 1)
    {
        var category = await CreateCategoryAsync(staff);
        var create = await staff.PostJsonAsync("/api/catalog/products", new
        {
            name = $"کالای تست {Guid.NewGuid():N}"[..24],
            description = "کالای ساخته‌شده برای تست",
            categoryId = category,
            salesUnit,
            price,
            minimumQuantity = minimum,
            quantityIncrement = increment,
            imageUrl = "/Uploads/seed/test-product.png",
            imageAlternativeText = "تصویر کالای تست"
        });
        await create.ExpectAsync(HttpStatusCode.Created, "create product");
        var productId = (await create.JsonAsync()).GetProperty("productId").GetGuid();

        var publish = await staff.PostJsonAsync($"/api/catalog/products/{productId}/publish", new { });
        await publish.ExpectAsync(HttpStatusCode.OK, $"publish product {productId}");

        if (stock > 0)
            await AddStockAsync(stockkeeper, productId, locationId, stock);
        return productId;
    }

    public static async Task AddStockAsync(Session stockkeeper, Guid productId, Guid locationId, decimal quantity)
    {
        var response = await stockkeeper.PostJsonAsync("/api/inventory/adjustments",
            new { productId, locationId, quantity, reason = "تست" });
        await response.ExpectAsync(HttpStatusCode.OK, $"add {quantity} stock to {productId}");
    }

    public static async Task<(Guid ZoneId, Guid MethodId)> CreateDeliveryAsync(Session staff, string city,
        decimal fee = 0)
    {
        var zone = await staff.PostJsonAsync("/api/admin/shipping/zones",
            new { name = $"منطقهٔ تست {Guid.NewGuid():N}"[..20], code = Code("Z"), province = "تهران", city });
        await zone.ExpectAsync(HttpStatusCode.Created, "create shipping zone");
        var zoneId = (await zone.JsonAsync()).GetProperty("id").GetGuid();

        var method = await staff.PostJsonAsync("/api/admin/shipping/methods",
            new
            {
                name = $"روش تست {Guid.NewGuid():N}"[..20],
                code = Code("M"),
                description = (string?)null,
                deliveryType = 1,
                baseFee = fee,
                freeOverAmount = (decimal?)null,
                estimatedDays = 1,
                sortOrder = 0
            });
        await method.ExpectAsync(HttpStatusCode.Created, "create shipping method");
        var methodId = (await method.JsonAsync()).GetProperty("id").GetGuid();

        var link = await staff.PutJsonAsync($"/api/admin/shipping/zones/{zoneId}/methods",
            new { methodIds = new[] { methodId } });
        await link.ExpectAsync(HttpStatusCode.OK, "link zone to method");
        return (zoneId, methodId);
    }

    public static async Task<Guid> CreateSlotAsync(Session staff, int capacity)
    {
        var slot = await staff.PostJsonAsync("/api/admin/shipping/slots",
            new
            {
                name = $"بازهٔ تست {Guid.NewGuid():N}"[..20],
                dayOfWeek = (int?)null,
                startTime = "09:00:00",
                endTime = "12:00:00",
                capacity
            });
        await slot.ExpectAsync(HttpStatusCode.Created, "create delivery slot");
        return (await slot.JsonAsync()).GetProperty("id").GetGuid();
    }

    /// <summary>Creates and activates a coupon and returns both handles: the id the database uses and the code the shopper types.</summary>
    public static async Task<(Guid Id, string Code)> CreateCouponAsync(Session admin, string kind = "FixedAmount",
        decimal value = 100000, decimal minimumSubtotal = 0, int globalLimit = 0, int perUserLimit = 0,
        DateTimeOffset? endsAt = null)
    {
        var code = Code("CPN");
        var response = await admin.PostJsonAsync("/api/admin/coupons", new
        {
            code,
            kind = kind == "FixedAmount" ? 2 : 1,
            value,
            minimumSubtotal,
            // A coupon must start before it ends. When the caller pins an end date (an expired coupon
            // probe), the window still has to open earlier, so the start is always in the past.
            startsAt = DateTimeOffset.UtcNow.AddDays(-1),
            endsAt,
            globalLimit,
            perUserLimit,
            isExclusive = false
        });
        await response.ExpectAsync(HttpStatusCode.Created, "create coupon");
        var id = (await response.JsonAsync()).GetProperty("id").GetGuid();

        var activate = await admin.PostJsonAsync($"/api/admin/coupons/{id}/status", new { status = 2 });
        await activate.ExpectAsync(HttpStatusCode.OK, "activate coupon");
        return (id, code);
    }

    public static async Task<string> CreateCouponCodeAsync(Session admin, string kind = "FixedAmount",
        decimal value = 100000, decimal minimumSubtotal = 0, int globalLimit = 0, int perUserLimit = 0,
        DateTimeOffset? endsAt = null)
    {
        var code = Code("CPN");
        var response = await admin.PostJsonAsync("/api/admin/coupons", new
        {
            code,
            kind = kind == "FixedAmount" ? 2 : 1,
            value,
            minimumSubtotal,
            startsAt = DateTimeOffset.UtcNow.AddDays(-1),
            endsAt,
            globalLimit,
            perUserLimit,
            isExclusive = false
        });
        await response.ExpectAsync(HttpStatusCode.Created, "create coupon");
        var id = (await response.JsonAsync()).GetProperty("id").GetGuid();
        var activate = await admin.PostJsonAsync($"/api/admin/coupons/{id}/status", new { status = 2 });
        await activate.ExpectAsync(HttpStatusCode.OK, "activate coupon");
        return code;
    }

    public static async Task<Guid> CreatePaymentChannelAsync(Session staff)
    {
        var response = await staff.PostJsonAsync("/api/payments/channels", new
        {
            name = $"درگاه تست {Guid.NewGuid():N}"[..20],
            kind = 1,
            provider = "Simulated",
            terminalName = (string?)null,
            accountingAccountId = Guid.NewGuid()
        });
        await response.ExpectAsync(HttpStatusCode.Created, "create payment channel");
        var body = await response.JsonAsync();
        return body.TryGetProperty("id", out var id) ? id.GetGuid() : body.GetProperty("Id").GetGuid();
    }

    /// <summary>
    /// The chart of accounts a sales posting resolves by code (§7). A freshly migrated database has
    /// none, and a sale with a missing account is deliberately recorded as a posting failure instead
    /// of a lost sale, so a test that asserts the posting must create the codes it needs first.
    /// </summary>
    public static async Task EnsureSalesAccountsAsync(Session admin)
    {
        var existing = await admin.GetAsync("/api/accounting/accounts");
        await existing.ExpectAsync(HttpStatusCode.OK, "read the chart of accounts");
        var codes = (await existing.JsonAsync()).EnumerateArray()
            .Select(row => row.GetProperty("code").GetString())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var wanted = new (string Code, string Name, int Type)[]
        {
            ("1100", "حساب‌های دریافتنی", 1),
            ("4100", "درآمد فروش", 4),
            ("2200", "مالیات بر ارزش افزوده پرداختنی", 2)
        };
        foreach (var account in wanted.Where(account => !codes.Contains(account.Code)))
        {
            var created = await admin.PostJsonAsync("/api/accounting/accounts",
                new { code = account.Code, name = account.Name, type = account.Type });
            await created.ExpectAsync(HttpStatusCode.Created, $"create the accounting account {account.Code}");
        }
    }

    /// <summary>
    /// Places an order the way the storefront does: the client sends only the product and the
    /// quantity, never a price. The order is confirmed, which is the point at which stock is held.
    /// </summary>
    public static async Task<(HttpResponseMessage Response, Guid OrderId)> PlaceOrderAsync(Session session,
        Guid productId, decimal quantity, Guid? zoneId = null, Guid? methodId = null, Guid? slotId = null,
        string? couponCode = null, string? idempotencyKey = null)
    {
        var response = await session.PostJsonAsync("/api/orders", new
        {
            customerName = "مشتری تست",
            paymentChannelId = (Guid?)null,
            lines = new[] { new { productId, quantity } },
            confirm = true,
            shippingMethodId = methodId,
            shippingZoneId = zoneId,
            deliverySlotId = slotId,
            deliveryDate = slotId.HasValue ? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)) : (DateOnly?)null,
            shippingFee = 0,
            couponCode,
            city = "تهران"
        }, idempotencyKey ?? Guid.NewGuid().ToString("N"));

        if (response.StatusCode == HttpStatusCode.Created)
            return (response, (await response.JsonAsync()).GetProperty("id").GetGuid());
        return (response, Guid.Empty);
    }

    /// <summary>Registers a fresh shopper and returns a signed-in session.</summary>
    public static async Task<Session> RegisterCustomerAsync(ApiFixture fixture, string? email = null)
    {
        var address = email ?? $"shopper-{Guid.NewGuid():N}@onlineshop.local";
        var register = await fixture.Anonymous.PostJsonAsync("/api/auth/register",
            new { email = address, password = "Aa@123456", displayName = "مشتری تازه" });
        await register.ExpectAsync(HttpStatusCode.Created, $"register {address}");
        return await fixture.LoginAsync(address, backOfficeEndpoint: false);
    }

    /// <summary>Opens a payment for an order and returns the gateway token and signature the buyer's browser would carry back.</summary>
    public static async Task<(string Token, string Signature)> StartPaymentAsync(Session payer, Guid orderId,
        Guid channelId)
    {
        var started = await payer.PostJsonAsync("/api/payments/checkout", new { orderId, channelId });
        await started.ExpectAsync(HttpStatusCode.OK, $"start payment for order {orderId}");
        var redirect = (await started.JsonAsync()).GetProperty("redirectUrl").GetString()!;
        var query = new Uri(redirect).Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .ToDictionary(part => part[0], part => Uri.UnescapeDataString(part[1]));
        return (query["token"]!, query["sig"]!);
    }

    public static Task<HttpResponseMessage> ConfirmPaymentAsync(Session anyone, string token, string signature,
        string status = "success") =>
        anyone.PostJsonAsync("/api/payments/callback", new { token, status, signature });
}
