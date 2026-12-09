using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;
using Xunit.Abstractions;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class CatalogPayloadProfileIntegrationTests(ApiFixture fixture, ITestOutputHelper output)
{
    [Fact]
    public async Task Product_list_reports_description_and_discount_tier_payload_shares()
    {
        var categoryId = await TestData.CreateCategoryAsync(fixture.BackOffice);
        var name = $"Payload profile {Guid.NewGuid():N}";
        var description = string.Concat(Enumerable.Repeat("Catalog payload fixture description. ", 40)).TrimEnd();
        using var created = await fixture.BackOffice.PostJsonAsync("/api/catalog/products", new
        {
            name,
            description,
            categoryId,
            salesUnit = "Piece",
            price = 250_000m,
            minimumQuantity = 1m,
            quantityIncrement = 1m,
            quantityDiscounts = new[]
            {
                new { minimumQuantity = 2m, percentage = 5m },
                new { minimumQuantity = 5m, percentage = 10m },
                new { minimumQuantity = 10m, percentage = 15m }
            },
            imageUrl = "/Uploads/seed/test-product.png",
            imageAlternativeText = "Catalog payload profile fixture"
        });
        await created.ExpectAsync(HttpStatusCode.Created, "create catalog payload fixture");
        var productId = (await created.JsonAsync()).GetProperty("productId").GetGuid();

        using var published = await fixture.BackOffice.PostJsonAsync($"/api/catalog/products/{productId}/publish", new { });
        await published.ExpectAsync(HttpStatusCode.OK, "publish catalog payload fixture");

        using var response = await fixture.Anonymous.GetAsync(
            $"/api/catalog/products?search={Uri.EscapeDataString(name)}&pageSize=10");
        await response.ExpectAsync(HttpStatusCode.OK, "read catalog payload fixture");
        var body = await response.Content.ReadAsStringAsync();
        var responseJson = JsonDocument.Parse(body);
        var items = responseJson.RootElement.GetProperty("items");
        var item = Assert.Single(items.EnumerateArray());
        Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("slug").GetString()));
        Assert.Equal(description, item.GetProperty("description").GetString());
        Assert.Equal(3, item.GetProperty("quantityPolicy").GetProperty("discountTiers").GetArrayLength());

        var totalBytes = Encoding.UTF8.GetByteCount(body);
        var withoutDescription = JsonNode.Parse(body)!.AsObject();
        Assert.True(withoutDescription["items"]!.AsArray()[0]!.AsObject().Remove("description"));
        var withoutDescriptionBytes = JsonSerializer.SerializeToUtf8Bytes(withoutDescription).Length;

        var withoutTiers = JsonNode.Parse(body)!.AsObject();
        Assert.True(withoutTiers["items"]!.AsArray()[0]!["quantityPolicy"]!.AsObject().Remove("discountTiers"));
        var withoutTiersBytes = JsonSerializer.SerializeToUtf8Bytes(withoutTiers).Length;

        var descriptionBytes = totalBytes - withoutDescriptionBytes;
        var tiersBytes = totalBytes - withoutTiersBytes;
        output.WriteLine($"Catalog list payload: {totalBytes} UTF-8 bytes.");
        output.WriteLine($"description marginal contribution: {descriptionBytes} bytes ({descriptionBytes * 100m / totalBytes:F1}%).");
        output.WriteLine($"discountTiers marginal contribution: {tiersBytes} bytes ({tiersBytes * 100m / totalBytes:F1}%).");

        Assert.True(descriptionBytes > 0);
        Assert.True(tiersBytes > 0);
    }
}
