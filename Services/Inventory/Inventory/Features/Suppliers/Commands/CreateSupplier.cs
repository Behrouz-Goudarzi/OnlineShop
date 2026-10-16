using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Inventory.Domain.Suppliers;
using OnlineShop.Services.Inventory.Domain.Suppliers.Enumerations;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Suppliers.Commands;
internal sealed record CreateSupplierRequest(string Name, string Kind, string? Phone = null, string? Notes = null);
internal static class CreateSupplier
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/inventory/suppliers", async (CreateSupplierRequest request, IInventoryDbContext db, CancellationToken ct) =>
        { var kind = Enumeration.GetAll<SupplierKind>().SingleOrDefault(x => x.Name == request.Kind) ?? throw new ArgumentException("Invalid supplier kind."); var supplier = Supplier.Create(request.Name, kind, request.Phone, request.Notes); db.Set<Supplier>().Add(supplier); await db.SaveChangesAsync(ct); return Results.Created($"/api/inventory/suppliers/{supplier.Id.Value}", new { supplier.Id.Value }); }).WithName("CreateSupplier"); return endpoints;
    }
}
