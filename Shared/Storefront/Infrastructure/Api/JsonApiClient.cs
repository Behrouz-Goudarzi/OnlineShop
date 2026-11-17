using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using OnlineShop.Storefront.Models;

namespace OnlineShop.Storefront.Infrastructure.Api;

public abstract class JsonApiClient(HttpClient http)
{
    protected async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct, Action<HttpRequestMessage>? configure = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            configure?.Invoke(request);
            if (body is not null) request.Content = JsonContent.Create(body,
                StorefrontJsonContext.Default.GetTypeInfo(body.GetType())
                    ?? throw new ApiException("Unsupported store request contract."));
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
                throw new ApiException(response.StatusCode switch
                {
                    System.Net.HttpStatusCode.Unauthorized => "Please sign in through the store's account provider.",
                    System.Net.HttpStatusCode.NotFound => "This item or service is unavailable.",
                    System.Net.HttpStatusCode.Conflict => "The cart changed. Refresh it before trying again.",
                    _ => "The store could not complete this request. Please try again."
                }, response.StatusCode);
            var metadata = StorefrontJsonContext.Default.GetTypeInfo(typeof(T)) as JsonTypeInfo<T>
                ?? throw new ApiException("Unsupported store response contract.");
            var result = await response.Content.ReadFromJsonAsync(metadata, ct)
                ?? throw new ApiException("The store returned an empty response.");
            if (result switch
            {
                ProductPage page => page.Items is null || page.TotalCount < 0,
                Product product => string.IsNullOrWhiteSpace(product.Id) || string.IsNullOrWhiteSpace(product.Name) || string.IsNullOrWhiteSpace(product.Currency),
                CartSnapshot cart => cart.Items is null || string.IsNullOrWhiteSpace(cart.Currency) || cart.Items.Any(line => line.Product is null || line.Quantity < 1),
                OrderReceipt order => string.IsNullOrWhiteSpace(order.Id) || string.IsNullOrWhiteSpace(order.Status) || string.IsNullOrWhiteSpace(order.Currency),
                OrderPageResponse page => page.Items is null || page.TotalCount < 0,
                _ => false
            }) throw new ApiException("The store returned an incomplete response.");
            return result;
        }
        catch (JsonException ex) { throw new ApiException("The store returned an unexpected response.", inner: ex); }
        catch (HttpRequestException ex) { throw new ApiException("Cannot reach the store. Check your connection and retry.", inner: ex); }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        { throw new ApiException("The store took too long to respond. Please retry.", inner: ex); }
    }

    protected async Task SendNoContentAsync(HttpMethod method, string path, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) throw new ApiException("The store could not complete this request.", response.StatusCode);
    }

    protected static string IdPath(string path, string id) => $"{path.TrimEnd('/')}/{Uri.EscapeDataString(id)}";
}
