using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Pricing;

namespace OnlineShop.Services.Pos.Features.Sales;

internal static class QuotePosSale
{
    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/sales/quote", HandleAsync).WithName("QuotePosSale");

    private static async Task<IResult> HandleAsync(IReadOnlyList<RecordPosSaleLineRequest> lines,
        IProductSnapshotReader products, IOptions<PricingOptions> pricingOptions, CancellationToken cancellationToken)
    {
        if (lines is not { Count: > 0 and <= 100 } || lines.Any(line => line.ProductId == Guid.Empty || line.Quantity <= 0))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["lines"] = ["حداقل یک کالای معتبر الزامی است."] });
        var productIds = lines.Select(line => line.ProductId).Distinct().ToArray();
        var snapshots = await products.GetManyAsync(productIds, cancellationToken);
        var productsById = snapshots.ToDictionary(product => product.ProductId);
        if (productsById.Count != productIds.Length) return Results.ValidationProblem(new Dictionary<string, string[]> { ["lines"] = ["یک یا چند کالا در کاتالوگ فعال نیست."] });
        var pricingLines = lines.Select(line =>
        {
            var product = productsById[line.ProductId];
            return new PricingLineInput(product.ProductId, product.Name, product.UnitPrice, line.Quantity,
                product.ByWeight, product.MinimumQuantity, product.Increment, product.MaximumQuantity, product.DiscountTiers);
        }).ToArray();
        var quote = PricingCalculator.Quote(pricingLines, pricingOptions.Value);
        return Results.Ok(new
        {
            quote.Total,
            quote.Currency,
            Lines = quote.Lines.Select(line => new { line.ProductId, line.Name, line.UnitPrice, line.Quantity, line.Gross, line.Discount, line.Tax, line.Net })
        });
    }
}
