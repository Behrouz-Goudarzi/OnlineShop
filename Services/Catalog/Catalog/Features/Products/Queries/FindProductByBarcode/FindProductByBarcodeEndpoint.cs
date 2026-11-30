using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Persistence;

namespace OnlineShop.Services.Catalog.Features.Products.Queries.FindProductByBarcode;

internal static class FindProductByBarcodeEndpoint
{
    internal static IEndpointRouteBuilder MapFindProductByBarcodeEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog/barcodes/{code}", HandleAsync)
            .WithName("FindProductByBarcode")
            .RequireAuthorization("Cashier");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(string code, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var normalized = code.Trim();
        if (normalized.Length is < 1 or > 80) return Results.BadRequest();
        var barcode = await db.Query<ProductBarcode>().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Code == normalized, cancellationToken);
        if (barcode is null) return Results.NotFound();
        var product = await db.Query<Product>().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == barcode.ProductId, cancellationToken);
        if (product is null) return Results.NotFound();
        return Results.Ok(new
        {
            ProductId = product.Id.Value,
            product.Name,
            product.Sku,
            Barcode = barcode.Code,
            Format = barcode.Format.ToString(),
            SalesUnit = product.SalesUnit.Name,
            PricePerUnit = product.PricingPolicy.PricePerUnit,
            MinimumQuantity = product.PricingPolicy.MinimumOrderQuantity,
            OrderIncrement = product.PricingPolicy.OrderIncrement
        });
    }
}
