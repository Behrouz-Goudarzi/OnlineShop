using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.ChangeShippingMethodStatus;

internal static class ChangeShippingMethodStatusHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, bool activate, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var method = await db.Set<ShippingMethod>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (method is null) return Results.NotFound();

        if (activate) method.Activate();
        else method.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(method.ToResponse());
    }
}
