using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.DeleteShippingMethod;

internal static class DeleteShippingMethodHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, IShippingDbContext db, CancellationToken cancellationToken)
    {
        var method = await db.Set<ShippingMethod>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (method is null) return Results.NotFound();

        db.Set<ShippingMethod>().Remove(method);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}
