using System.Net.Http.Json;
using System.Text.Json;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class PublicCommentPaginationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Approved_comments_are_returned_in_bounded_stable_pages()
    {
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow;
        for (var index = 0; index < 55; index++)
        {
            await Sql.StatementAsync(
                "INSERT INTO [Engagement].[ProductComments] " +
                "([Id], [UserId], [ProductId], [DisplayName], [Text], [CreatedAt], [IsApproved]) " +
                "VALUES (@id, @user, @product, @name, @text, @created, 1)",
                ("@id", Guid.NewGuid()), ("@user", userId), ("@product", productId),
                ("@name", $"Customer {index}"), ("@text", $"Comment {index}"), ("@created", createdAt));
        }

        await Sql.StatementAsync(
            "INSERT INTO [Engagement].[ProductComments] " +
            "([Id], [UserId], [ProductId], [DisplayName], [Text], [CreatedAt], [IsApproved]) " +
            "VALUES (@id, @user, @product, N'Hidden', N'Pending', @created, 0)",
            ("@id", Guid.NewGuid()), ("@user", userId), ("@product", productId), ("@created", createdAt));

        var first = await ReadPageAsync(productId, skip: 0, take: 20);
        var second = await ReadPageAsync(productId, skip: 20, take: 20);
        var third = await ReadPageAsync(productId, skip: 40, take: 20);
        var repeatedFirst = await ReadPageAsync(productId, skip: 0, take: 20);
        var capped = await ReadPageAsync(productId, skip: 0, take: 500);

        Assert.Equal(20, first.Length);
        Assert.Equal(20, second.Length);
        Assert.Equal(15, third.Length);
        Assert.Equal(first.Select(ReadId), repeatedFirst.Select(ReadId));
        Assert.Equal(55, first.Concat(second).Concat(third).Select(ReadId).Distinct().Count());
        Assert.DoesNotContain(first.Concat(second).Concat(third), item =>
            item.GetProperty("displayName").GetString() == "Hidden");
        Assert.Equal(50, capped.Length);
    }

    private async Task<JsonElement[]> ReadPageAsync(Guid productId, int skip, int take)
    {
        using var response = await fixture.Anonymous.Client.GetAsync(
            $"/api/products/{productId}/comments?skip={skip}&take={take}");
        Assert.True(response.IsSuccessStatusCode,
            $"Comment page request failed: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<JsonElement[]>())!;
    }

    private static Guid ReadId(JsonElement item) => item.GetProperty("id").GetGuid();
}
