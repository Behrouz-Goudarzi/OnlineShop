using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;
using OnlineShop.Services.Catalog.Persistence;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class GetProductsOrderingTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("price-asc")]
    [InlineData("price-desc")]
    public void Equal_primary_sort_values_use_product_id_across_pages(string? sort)
    {
        var products = Enumerable.Range(1, 3)
            .Select(index => Product.CreateByPiece($"Product {index}", "Description", 100m))
            .ToArray();
        foreach (var product in products)
            product.UpdateDetails("Same name", "Description");

        var source = products.OrderByDescending(product => product.Id).AsQueryable();
        var ordered = GetProductsHandler.ApplyOrdering(source, sort);
        var expected = products.OrderBy(product => product.Id).Select(product => product.Id).ToArray();
        var paged = Enumerable.Range(0, products.Length)
            .SelectMany(page => ordered.Skip(page).Take(1).Select(product => product.Id))
            .ToArray();

        Assert.Equal(expected, paged);
        Assert.Equal(products.Length, paged.Distinct().Count());
    }

    [Theory]
    [InlineData("price-asc")]
    [InlineData("price-desc")]
    public void Price_sort_uses_the_display_unit_price_for_weighted_products(string sort)
    {
        var rice = Product.Create("Rice", "Description", 200_000m);
        var saffron = Product.Create("Saffron", "Description", 10_000_000m);
        var package = Product.CreatePackaged("Package", "Description", 500_000m);

        var names = GetProductsHandler.ApplyOrdering(new[] { rice, saffron, package }.AsQueryable(), sort)
            .Select(product => product.Name)
            .ToArray();

        var expected = sort == "price-asc"
            ? new[] { "Rice", "Package", "Saffron" }
            : new[] { "Saffron", "Package", "Rice" };
        Assert.Equal(expected, names);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("price-asc")]
    [InlineData("price-desc")]
    public void Sql_server_page_query_orders_by_product_id_after_the_primary_key(string? sort)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=CatalogOrderingTranslation;")
            .Options;
        using var db = new CatalogDbContext(options);

        var sql = GetProductsHandler.ApplyOrdering(db.Query<Product>(), sort)
            .Skip(1)
            .Take(1)
            .ToQueryString();
        var orderStart = sql.IndexOf("ORDER BY ", StringComparison.Ordinal) + "ORDER BY ".Length;
        var offsetStart = sql.IndexOf("OFFSET", orderStart, StringComparison.Ordinal);
        var orderBy = sql[orderStart..offsetStart]
            .Split(',', StringSplitOptions.TrimEntries);

        Assert.Equal(2, orderBy.Length);
        Assert.EndsWith("[Id]", orderBy[1].Trim());
    }
}
