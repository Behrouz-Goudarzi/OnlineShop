using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Persistence;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ManageProductBarcode;

internal sealed record ManageProductBarcodeRequest(string Code, string Format);

internal static class ManageProductBarcodeEndpoint
{
    internal static IEndpointRouteBuilder MapManageProductBarcodeEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products/{productId:guid}/barcodes", AddAsync).WithName("AddProductBarcode");
        endpoints.MapDelete("/api/catalog/products/{productId:guid}/barcodes/{barcodeId:guid}", RemoveAsync).WithName("RemoveProductBarcode");
        return endpoints;
    }

    private static async Task<IResult> AddAsync(Guid productId, ManageProductBarcodeRequest request,
        ICatalogDbContext db, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<ProductBarcodeFormat>(request.Format, true, out var format) || !Enum.IsDefined(format))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["format"] = ["قالب بارکد معتبر نیست."] });

        var productKey = new ProductId(productId);
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == productKey, cancellationToken);
        if (product is null) return Results.NotFound();
        ProductBarcode barcode;
        try
        {
            barcode = ProductBarcode.Create(productKey, request.Code, format);
            if (await db.Query<ProductBarcode>().AsNoTracking().AnyAsync(item => item.Code == barcode.Code, cancellationToken))
                return Results.Conflict(new { message = "این بارکد قبلاً به کالایی اختصاص یافته است." });
            product.AddBarcode(barcode);
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["code"] = [exception.Message] });
        }
        catch (InvalidOperationException exception)
        {
            return Results.Conflict(new { message = exception.Message });
        }

        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) { return Results.Conflict(new { message = "این بارکد قبلاً به کالایی اختصاص یافته است." }); }
        return Results.Ok(product.Barcodes.Select(item => new { item.Id, item.Code, Format = item.Format.ToString() }));
    }

    private static async Task<IResult> RemoveAsync(Guid productId, Guid barcodeId, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var key = new ProductId(productId);
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == key, cancellationToken);
        if (product is null) return Results.NotFound();
        try { product.RemoveBarcode(barcodeId); }
        catch (InvalidOperationException) { return Results.NotFound(); }
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}
