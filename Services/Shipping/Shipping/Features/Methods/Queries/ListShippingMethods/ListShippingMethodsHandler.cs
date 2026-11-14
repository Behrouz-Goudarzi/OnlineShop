using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Methods.Queries.ListShippingMethods;

internal static class ListShippingMethodsHandler
{
    internal static Task<List<ShippingMethodResponse>> HandleAsync(IShippingDbContext db, bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = db.Query<ShippingMethod>();
        if (!includeInactive) query = query.Where(x => x.Active);
        return query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
            .Select(ShippingMethodMappings.Selector)
            .ToListAsync(cancellationToken);
    }
}
