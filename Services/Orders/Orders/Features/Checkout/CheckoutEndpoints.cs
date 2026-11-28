using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.Pricing;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Orders.Features.Checkout;

internal sealed record CheckoutItem(Guid ProductId, decimal Quantity);

internal sealed record CheckoutQuoteRequest(Guid? AddressId, string? City, IReadOnlyList<CheckoutItem> Items,
    Guid? ShippingMethodId = null, Guid? ShippingZoneId = null, Guid? DeliverySlotId = null,
    string? CouponCode = null);

internal sealed record CheckoutQuoteLine(Guid ProductId, string Name, decimal UnitPrice, decimal Quantity,
    decimal Gross, decimal Discount, decimal Net, decimal Tax, decimal TaxRate);

internal sealed record CheckoutQuote(Guid? AddressId, string? City, Guid? ZoneId, string? ZoneName,
    IReadOnlyList<ShippingMethodOption> ShippingMethods, IReadOnlyList<DeliverySlotOption> DeliverySlots,
    IReadOnlyList<CheckoutQuoteLine> Lines, decimal Subtotal, decimal Discount, decimal Shipping, decimal Tax,
    decimal Total, string Currency, IReadOnlyList<string> Warnings);

internal sealed record CheckoutOrderRequest(Guid AddressId, Guid PaymentChannelId, IReadOnlyList<CheckoutItem> Items,
    Guid ShippingMethodId, Guid ShippingZoneId, Guid? DeliverySlotId = null, DateOnly? DeliveryDate = null,
    string? CouponCode = null);

/// <summary>An address typed straight into checkout by a visitor who has no account (§8 guest checkout).</summary>
internal sealed record GuestAddress(string ReceiverName, string Phone, string Province, string City,
    string PostalCode, string Line1);

internal sealed record GuestCheckoutRequest(GuestAddress Address, Guid PaymentChannelId,
    IReadOnlyList<CheckoutItem> Items, Guid ShippingMethodId, Guid ShippingZoneId, Guid? DeliverySlotId = null,
    DateOnly? DeliveryDate = null, string? CouponCode = null);

internal sealed record CheckoutOptionsResponse(IReadOnlyList<CustomerAddressSnapshot> Addresses,
    ShippingOptionsSnapshot? Delivery);

/// <summary>
/// §8 one-page checkout: the address book, the delivery options for the chosen address, a quote from
/// the same pricing engine the order uses, and the order itself. The order is written by the ordinary
/// create-order handler, so idempotency, stock reservation, coupon re-validation, the cash-on-delivery
/// rules and the delivery-slot take all run in one place.
/// </summary>
internal static class CheckoutEndpoints
{
    internal static IEndpointRouteBuilder MapCheckoutEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/checkout").RequireAuthorization("CustomerOrBackOffice");
        group.MapGet("/options", GetOptionsAsync).WithName("GetCheckoutOptions");
        // Pricing a basket is read-only and shows no personal data, so a guest may ask for it.
        group.MapPost("/quote", QuoteAsync).WithName("QuoteCheckout").AllowAnonymous().RequireRateLimiting("public-write");
        // Submitting a checkout writes an order, takes stock and reserves a slot, so it carries the
        // same per-IP public-write ceiling as the anonymous cart endpoints (D-17, §12).
        group.MapPost("/orders", CreateOrderAsync).WithName("CreateCheckoutOrder").RequireRateLimiting("public-write");
        // A visitor without an account can still buy: the address is typed into the form and the
        // order is written with no owner. Everything else (stock, coupon, slot, COD, idempotency)
        // goes through the same handler as a signed-in checkout.
        group.MapPost("/guest-orders", CreateGuestOrderAsync).WithName("CreateGuestCheckoutOrder").AllowAnonymous().RequireRateLimiting("public-write");
        return endpoints;
    }

    private static async Task<IResult> GetOptionsAsync(Guid? addressId, decimal? subtotal,
        ICustomerAddressReader addresses, IShippingOptionsReader shipping, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();

        var book = await addresses.ListAsync(userId.Value, cancellationToken);
        var chosen = addressId is { } id ? book.FirstOrDefault(item => item.Id == id) : book.FirstOrDefault();
        ShippingOptionsSnapshot? delivery = null;
        if (chosen is not null)
            delivery = await shipping.GetForCityAsync(chosen.City, subtotal ?? 0, 7, cancellationToken);

        return Results.Ok(new CheckoutOptionsResponse(book, delivery));
    }

    private static async Task<IResult> QuoteAsync(CheckoutQuoteRequest request, ICustomerAddressReader addresses,
        IShippingOptionsReader shipping, IShippingQuoteReader shippingQuotes, IProductSnapshotReader products,
        IOptions<PricingOptions> options, Currency currency, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
            return Results.Problem("برای محاسبهٔ قیمت، حداقل یک کالا لازم است.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });

        string? city = request.City;
        var userId = UserId(principal);
        if (request.AddressId is { } addressId)
        {
            if (userId is null) return Results.Forbid();
            var address = await addresses.GetAsync(addressId, userId.Value, cancellationToken);
            if (address is null) return Results.NotFound();
            city = address.City;
        }

        var snapshots = await products.GetManyAsync(request.Items.Select(item => item.ProductId).Distinct().ToArray(),
            cancellationToken);
        var byId = snapshots.ToDictionary(product => product.ProductId);
        var inputs = new List<PricingLineInput>(request.Items.Count);
        foreach (var item in request.Items)
        {
            if (!byId.TryGetValue(item.ProductId, out var product))
                return Results.Problem("یکی از کالاها پیدا نشد یا برای فروش در دسترس نیست.",
                    statusCode: StatusCodes.Status400BadRequest,
                    extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.CartProductUnavailable });
            inputs.Add(new PricingLineInput(product.ProductId, product.Name, product.UnitPrice, item.Quantity,
                product.ByWeight, product.MinimumQuantity, product.Increment, product.MaximumQuantity,
                product.DiscountTiers));
        }

        var priced = PricingCalculator.Quote(inputs, options.Value, currency.Code);
        ShippingOptionsSnapshot? delivery = null;
        if (!string.IsNullOrWhiteSpace(city))
            delivery = await shipping.GetForCityAsync(city, priced.Subtotal - priced.Discount, 7, cancellationToken);

        decimal shippingFee = 0;
        if (delivery is not null && request.ShippingMethodId is { } methodId && request.ShippingZoneId is { } zoneId)
        {
            var fee = await shippingQuotes.GetFeeAsync(priced.Subtotal - priced.Discount, zoneId, methodId,
                request.DeliverySlotId, cancellationToken);
            if (!fee.HasValue)
                return Results.Problem("روش ارسال یا منطقهٔ انتخاب‌شده فعال یا معتبر نیست.",
                    statusCode: StatusCodes.Status400BadRequest,
                    extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.ShippingZoneIncomplete });
            shippingFee = fee.Value;
        }

        var total = priced.Subtotal - priced.Discount + shippingFee;
        return Results.Ok(new CheckoutQuote(request.AddressId, city, delivery?.ZoneId, delivery?.ZoneName,
            delivery?.Methods ?? [], delivery?.Slots ?? [],
            priced.Lines.Select(line => new CheckoutQuoteLine(line.ProductId, line.Name, line.UnitPrice, line.Quantity,
                line.Gross, line.TotalDiscount, line.Net, line.Tax, line.TaxRate)).ToArray(),
            priced.Subtotal, priced.Discount, shippingFee, priced.Tax, total, priced.Currency, priced.Warnings));
    }

    private static async Task<IResult> CreateOrderAsync(CheckoutOrderRequest request, HttpRequest httpRequest,
        ICustomerAddressReader addresses, ClaimsPrincipal principal, IOrdersDbContext db,
        IProductSnapshotReader products, IPaymentChannelSnapshotReader paymentChannels,
        ICashOnDeliveryPolicy cashOnDelivery, IShippingQuoteReader shippingQuotes, IShippingSlotReserver slotCapacity,
        IInventoryReservationService reservations, ICouponService coupons, IOptions<PricingOptions> pricingOptions,
        Currency currency, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        var address = await addresses.GetAsync(request.AddressId, userId.Value, cancellationToken);
        if (address is null) return Results.NotFound();

        // The address supplies the receiver and the city; the body never gets to invent either.
        var order = new CreateOrderRequest(address.ReceiverName, request.PaymentChannelId,
            request.Items.Select(item => new OrderLineRequest(item.ProductId, item.Quantity)).ToArray(),
            Confirm: true, request.ShippingMethodId, request.ShippingZoneId, request.DeliverySlotId,
            request.DeliveryDate, 0, request.CouponCode, address.City);

        return await CreateOrderHandler.HandleAsync(order, httpRequest, db, principal, products, paymentChannels,
            cashOnDelivery, shippingQuotes, slotCapacity, reservations, coupons, pricingOptions, currency,
            cancellationToken);
    }

    private static Guid? UserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static async Task<IResult> CreateGuestOrderAsync(GuestCheckoutRequest request, HttpRequest httpRequest,
        ClaimsPrincipal principal, IOrdersDbContext db, IProductSnapshotReader products,
        IPaymentChannelSnapshotReader paymentChannels, ICashOnDeliveryPolicy cashOnDelivery,
        IShippingQuoteReader shippingQuotes, IShippingSlotReserver slotCapacity,
        IInventoryReservationService reservations, ICouponService coupons, IOptions<PricingOptions> pricingOptions,
        Currency currency, CancellationToken cancellationToken)
    {
        NormalizedGuestAddress address;
        try
        {
            address = NormalizeGuestAddress(request.Address);
        }
        catch (DomainException exception)
        {
            return Results.Problem(exception.Message, statusCode: exception.StatusCode,
                extensions: new Dictionary<string, object?> { ["code"] = exception.Code });
        }

        var order = new CreateOrderRequest(address.ReceiverName, request.PaymentChannelId,
            request.Items.Select(item => new OrderLineRequest(item.ProductId, item.Quantity)).ToArray(),
            Confirm: true, request.ShippingMethodId, request.ShippingZoneId, request.DeliverySlotId,
            request.DeliveryDate, 0, request.CouponCode, address.City);

        return await CreateOrderHandler.HandleAsync(order, httpRequest, db, principal, products, paymentChannels,
            cashOnDelivery, shippingQuotes, slotCapacity, reservations, coupons, pricingOptions, currency,
            cancellationToken);
    }

    private sealed record NormalizedGuestAddress(string ReceiverName, string Phone, string Province, string City,
        string PostalCode, string Line1);

    /// <summary>
    /// The same rules the address book applies, so a guest address cannot be stored in a shape the
    /// shop would later refuse (Persian digits, a 98 prefix, a nine-digit postal code).
    /// </summary>
    private static NormalizedGuestAddress NormalizeGuestAddress(GuestAddress? address) =>
        new(AddressRules.Required(address?.ReceiverName, 120, "نام تحویل‌گیرنده"),
            AddressRules.NormalizePhone(address?.Phone),
            AddressRules.Required(address?.Province, 120, "استان"),
            AddressRules.Required(address?.City, 120, "شهر"),
            AddressRules.NormalizePostalCode(address?.PostalCode),
            AddressRules.Required(address?.Line1, 400, "نشانی"));
}
