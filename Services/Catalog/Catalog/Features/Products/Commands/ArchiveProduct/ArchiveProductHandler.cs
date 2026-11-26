using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ArchiveProduct;


internal static class ArchiveProductHandler
{
    internal static async Task<IResult> HandleAsync(Guid productId, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");

        if (product.Status == ProductStatus.Archived)
            return Results.Ok(new ArchiveProductResponse(product.Id.Value, product.Status.Name));

        try
        {
            product.Archive();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ArchiveProductResponse(product.Id.Value, product.Status.Name));
    }
}
