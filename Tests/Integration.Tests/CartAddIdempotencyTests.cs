using System.Net;
using System.Net.Http.Json;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class CartAddIdempotencyTests(ApiFixture fixture)
{
    [Fact]
    public async Task Retrying_the_same_add_key_does_not_add_the_quantity_twice()
    {
        var location = await TestData.CreateLocationAsync(fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(fixture.BackOffice, fixture.Warehouse, location, 120_000, 100);
        var cartId = Guid.NewGuid();
        var operationId = Guid.NewGuid();

        using var first = await AddAsync(product, cartId, operationId, 2);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        using var retry = await AddAsync(product, cartId, operationId, 2);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var retriedCart = await retry.JsonAsync();
        Assert.Equal(2, retriedCart.GetProperty("items")[0].GetProperty("quantity").GetInt32());

        using var reusedKey = await AddAsync(product, cartId, operationId, 3);
        Assert.Equal(HttpStatusCode.Conflict, reusedKey.StatusCode);
    }

    private Task<HttpResponseMessage> AddAsync(Guid productId, Guid cartId, Guid operationId, int quantity)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/cart/items")
        {
            Content = JsonContent.Create(new { productId, quantity })
        };
        request.Headers.TryAddWithoutValidation("X-Cart-Id", cartId.ToString());
        request.Headers.TryAddWithoutValidation("Idempotency-Key", operationId.ToString());
        return fixture.Anonymous.Client.SendAsync(request);
    }
}
