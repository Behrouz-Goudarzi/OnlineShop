using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Shipping.Features.Options;

/// <summary>
/// §8: what checkout shows once the customer has picked a city — the methods with their fee and the
/// delivery slots with the places still free.
/// </summary>
internal static class ShippingOptionsEndpoint
{
    internal static IEndpointRouteBuilder MapShippingOptionsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/shipping/options", HandleAsync)
            .WithName("GetShippingOptions")
            // Delivery fees and free places are public information: a guest must see them before
            // signing in, and the storefront shows them on the product page too.
            .AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(string city, decimal subtotal, int? daysAhead,
        IShippingOptionsReader reader, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(city))
            return Results.Problem("شهر را انتخاب کنید.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.ShippingAddressInvalid });
        if (subtotal < 0)
            return Results.Problem("مبلغ سبد معتبر نیست.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });

        var options = await reader.GetForCityAsync(city, subtotal, daysAhead ?? 7, cancellationToken);
        if (options is null)
            return Results.Problem("ارسال به این شهر انجام نمی‌شود.", statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?> { ["code"] = "shipping.out_of_area" });
        return Results.Ok(options);
    }
}
