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

    [Fact]
    public async Task Concurrent_identical_add_requests_apply_the_quantity_once()
    {
        var location = await TestData.CreateLocationAsync(fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(fixture.BackOffice, fixture.Warehouse, location, 120_000, 100);
        var cartId = Guid.NewGuid();
        var operationId = Guid.NewGuid();
        const int requestedQuantity = 2;
        var ready = 0;
        var allReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<HttpResponseMessage> SendWhenBothReadyAsync()
        {
            var request = CreateAddRequest(product, cartId, operationId, requestedQuantity);
            if (Interlocked.Increment(ref ready) == 2) allReady.TrySetResult();
            await release.Task;
            return await fixture.Anonymous.Client.SendAsync(request);
        }

        var firstSend = SendWhenBothReadyAsync();
        var secondSend = SendWhenBothReadyAsync();
        await allReady.Task;
        release.TrySetResult();
        var responses = await Task.WhenAll(firstSend, secondSend);

        try
        {
            var statuses = responses.Select(response => response.StatusCode).ToArray();
            Assert.Equal(HttpStatusCode.OK, statuses[0]);
            Assert.Equal(HttpStatusCode.OK, statuses[1]);

            // A separate GET uses a fresh request/context and reads the stored cart state,
            // independent of either add response snapshot.
            using var readRequest = new HttpRequestMessage(HttpMethod.Get, "/api/cart");
            readRequest.Headers.TryAddWithoutValidation("X-Cart-Id", cartId.ToString());
            using var storedCart = await fixture.Anonymous.Client.SendAsync(readRequest);
            Assert.Equal(HttpStatusCode.OK, storedCart.StatusCode);
            var stored = await storedCart.JsonAsync();
            var line = stored.GetProperty("items").EnumerateArray()
                .Single(item => item.GetProperty("product").GetProperty("id").GetString() == product.ToString());
            Assert.True(
                requestedQuantity == line.GetProperty("quantity").GetInt32(),
                $"Concurrent add responses were first={(int)statuses[0]} {statuses[0]}, second={(int)statuses[1]} {statuses[1]}; stored quantity must be exactly {requestedQuantity}.");
        }
        finally
        {
            foreach (var response in responses) response.Dispose();
        }
    }

    private Task<HttpResponseMessage> AddAsync(Guid productId, Guid cartId, Guid operationId, int quantity)
    {
        var request = CreateAddRequest(productId, cartId, operationId, quantity);
        return fixture.Anonymous.Client.SendAsync(request);
    }

    private static HttpRequestMessage CreateAddRequest(Guid productId, Guid cartId, Guid operationId, int quantity)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/cart/items")
        {
            Content = JsonContent.Create(new { productId, quantity })
        };
        request.Headers.TryAddWithoutValidation("X-Cart-Id", cartId.ToString());
        request.Headers.TryAddWithoutValidation("Idempotency-Key", operationId.ToString());
        return request;
    }
}
