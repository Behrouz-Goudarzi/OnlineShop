using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Suppliers;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Suppliers.Queries;
internal sealed record SupplierItem(Guid Id, string Name, string Kind, string KindTitle, string? Phone, string? Notes, bool IsActive);
internal static class GetSuppliers
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    { endpoints.MapGet("/api/inventory/suppliers", async (IInventoryDbContext db, CancellationToken ct) => Results.Ok(await db.Query<Supplier>().OrderBy(x => x.Name).Select(x => new SupplierItem(x.Id.Value, x.Name, x.Kind.Name, x.Kind.Title, x.Phone, x.Notes, x.IsActive)).ToListAsync(ct))).WithName("GetSuppliers"); return endpoints; }
}
