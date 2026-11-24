using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Shipping.Features.Quotes.Queries.GetShippingQuote;

internal static class GetShippingQuoteHandler
{
    internal static async Task<IResult> HandleAsync(ShippingQuoteRequest request, IShippingQuoteReader quotes,
        CancellationToken cancellationToken)
    {
        var fee = await quotes.GetFeeAsync(request.Subtotal, request.ZoneId, request.MethodId, request.DeliverySlotId,
            cancellationToken);
        return fee.HasValue
            ? Results.Ok(new ShippingQuoteResponse(request.ZoneId, request.MethodId, request.DeliverySlotId,
                request.Subtotal, fee.Value))
            : Results.NotFound();
    }
}
