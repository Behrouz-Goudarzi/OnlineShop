using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.UpdateShippingMethod;

internal static class UpdateShippingMethodHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, ShippingMethodRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var method = await db.Set<ShippingMethod>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (method is null) return Results.NotFound();

        var code = request.Code.Trim();
        if (await db.Query<ShippingMethod>().AnyAsync(x => x.Id != id && x.Code == code, cancellationToken))
            return Results.Conflict(new { message = "A shipping method with this code already exists." });

        method.Update(request.Name, code, request.Description, request.DeliveryType, request.BaseFee,
            request.FreeOverAmount, request.EstimatedDays, request.SortOrder);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(method.ToResponse());
    }
}
