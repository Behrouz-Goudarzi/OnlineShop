using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class PersianSearchIntegrationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Arabic_keyboard_letters_and_zwnj_match_a_persian_catalog_name()
    {
        var categoryId = await TestData.CreateCategoryAsync(fixture.BackOffice);
        using var created = await fixture.BackOffice.PostJsonAsync("/api/catalog/products", new
        {
            name = "کشمش یزد",
            description = "کالای آزمون جستجوی فارسی",
            categoryId,
            salesUnit = "Piece",
            price = 250_000m,
            minimumQuantity = 1m,
            quantityIncrement = 1m,
            imageUrl = "/Uploads/seed/test-product.png",
            imageAlternativeText = "تصویر کشمش"
        });
        await created.ExpectAsync(HttpStatusCode.Created, "create a Persian-named product");
        var productId = (await created.JsonAsync()).GetProperty("productId").GetGuid();
        using var published = await fixture.BackOffice.PostJsonAsync($"/api/catalog/products/{productId}/publish", new { });
        await published.ExpectAsync(HttpStatusCode.OK, "publish the Persian-named product");

        using var response = await fixture.Anonymous.GetAsync(
            $"/api/catalog/products?search={Uri.EscapeDataString("كشمش‌ يزد")}");
        await response.ExpectAsync(HttpStatusCode.OK, "search with Arabic keyboard variants");
        var items = (await response.JsonAsync()).GetProperty("items").EnumerateArray();
        Assert.Contains(items, product => product.GetProperty("id").GetGuid() == productId);
    }
}
