using System.Net;
using System.Net.Http.Json;
using OnlineShop.Storefront;
using OnlineShop.Storefront.Infrastructure.Api;
using OnlineShop.Storefront.Models;
using Xunit;

namespace Storefront.Tests;

public sealed class ApiClientTests
{
    [Fact]
    public async Task Product_queries_are_encoded_and_deduplicated()
    {
        var calls = 0;
        Uri? url = null;
        using var http = Client(async (request, ct) =>
        {
            Interlocked.Increment(ref calls); url = request.RequestUri;
            await Task.Delay(15, ct);
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new ProductPage([], 0)) };
        });
        var api = new ProductApiClient(http, new(), new());
        var query = new ProductQuery(Search: "milk & oats", Page: 2);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => api.GetProductsAsync(query)));
        Assert.Equal(1, calls);
        Assert.Contains("milk%20%26%20oats", url!.AbsoluteUri);
        Assert.Contains("page=2", url.Query);
    }

    [Fact]
    public async Task Cancelling_one_subscriber_does_not_cancel_shared_public_request()
    {
        var complete = new TaskCompletionSource<ProductPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cache = new PublicDataCache();
        using var ct = new CancellationTokenSource();
        var cancelled = cache.GetAsync("same", () => complete.Task, ct.Token);
        var remaining = cache.GetAsync<ProductPage>("same", () => throw new InvalidOperationException("Must deduplicate"), CancellationToken.None);
        ct.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        complete.SetResult(new([], 0));
        Assert.Equal(0, (await remaining).TotalCount);
    }

    [Fact]
    public async Task Failed_public_request_can_be_retried()
    {
        var cache = new PublicDataCache();
        await Assert.ThrowsAsync<ApiException>(() => cache.GetAsync<int>("fail", () => Task.FromException<int>(new ApiException("Offline")), default));
        Assert.Equal(3, await cache.GetAsync("fail", () => Task.FromResult(3), default));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Cart_http_errors_preserve_status_and_do_not_retry_writes(HttpStatusCode status)
    {
        var calls = 0;
        using var http = Client((_, _) => { calls++; return Task.FromResult(new HttpResponseMessage(status)); });
        var api = new CartApiClient(http, new());
        var error = await Assert.ThrowsAsync<ApiException>(() => api.AddItemAsync(new("milk", 1)));
        Assert.Equal(status, error.StatusCode);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Invalid_json_has_a_safe_actionable_error()
    {
        using var http = Client((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("not json") }));
        var api = new CartApiClient(http, new());
        var error = await Assert.ThrowsAsync<ApiException>(() => api.GetCartAsync());
        Assert.Contains("unexpected response", error.Message);
    }

    [Fact]
    public async Task An_incomplete_successful_response_is_not_an_order_confirmation()
    {
        using var http = Client((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") }));
        var api = new CommerceApiClient(http, new(), new OnlineShop.Storefront.Application.State.AuthSession());
        await Assert.ThrowsAsync<ApiException>(() => api.PlaceOrderAsync(new("home", "morning")));
    }

    [Fact]
    public async Task Order_history_flattens_the_paged_envelope()
    {
        using var http = Client((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                "{\"items\":[{\"id\":\"11111111-1111-1111-1111-111111111111\",\"customerName\":\"a@b.test\",\"createdAt\":\"2026-11-17T10:00:00+00:00\",\"status\":\"Confirmed\",\"total\":12.5,\"lineCount\":2,\"currency\":\"IRR\"}],\"page\":1,\"pageSize\":50,\"totalCount\":1}",
                System.Text.Encoding.UTF8, "application/json")
        }));
        var api = new CommerceApiClient(http, new(), new OnlineShop.Storefront.Application.State.AuthSession());
        var order = Assert.Single(await api.GetOrdersAsync());
        Assert.Equal("11111111-1111-1111-1111-111111111111", order.Id);
        Assert.Equal("Confirmed", order.Status);
        Assert.Equal(12.5m, order.Total);
        Assert.Equal("IRR", order.Currency);
    }

    [Fact]
    public async Task Place_order_sends_an_idempotency_key()
    {
        string? key = null;
        using var http = Client((request, _) =>
        {
            key = request.Headers.TryGetValues("Idempotency-Key", out var values) ? values.Single() : null;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(
                    "{\"id\":\"22222222-2222-2222-2222-222222222222\",\"status\":\"Confirmed\",\"total\":3.8,\"shippingFee\":0,\"currency\":\"IRR\"}",
                    System.Text.Encoding.UTF8, "application/json")
            });
        });
        var api = new CommerceApiClient(http, new(), new OnlineShop.Storefront.Application.State.AuthSession());
        var receipt = await api.PlaceOrderAsync(new("home", "morning"));
        Assert.False(string.IsNullOrWhiteSpace(key));
        Assert.Equal("Confirmed", receipt.Status);
    }

    [Fact]
    public async Task Caller_cancellation_is_not_rewritten_as_an_api_failure()
    {
        using var http = Client(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return new(HttpStatusCode.OK); });
        var api = new CartApiClient(http, new());
        using var source = new CancellationTokenSource();
        source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => api.GetCartAsync(source.Token));
    }

    private static HttpClient Client(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) =>
        new(new Handler(handler)) { BaseAddress = new("https://store.example.invalid/") };
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
