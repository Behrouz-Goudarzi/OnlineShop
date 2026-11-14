using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.CreateShippingMethod;

internal static class CreateShippingMethodHandler
{
    internal static async Task<IResult> HandleAsync(ShippingMethodRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        if (await db.Query<ShippingMethod>().AnyAsync(x => x.Code == code, cancellationToken))
            return Results.Conflict(new { message = "A shipping method with this code already exists." });

        var method = ShippingMethod.Create(request.Name, code, request.Description, request.DeliveryType,
            request.BaseFee, request.FreeOverAmount, request.EstimatedDays, request.SortOrder);
        db.Set<ShippingMethod>().Add(method);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/admin/shipping/methods/{method.Id}", method.ToResponse());
    }
}
