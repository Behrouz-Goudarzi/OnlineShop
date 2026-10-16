using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Engagement.Domain;
using OnlineShop.Services.Engagement.Domain.StronglyTypeds;
using OnlineShop.Services.Engagement.Persistence;

namespace OnlineShop.Services.Engagement.Features.Favorites;

internal static class FavoriteEndpoints
{
    internal static IEndpointRouteBuilder MapFavoriteEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/wishlist", GetAsync).RequireAuthorization("Customer");
        endpoints.MapPost("/api/wishlist", AddAsync).RequireAuthorization("Customer");
        endpoints.MapDelete("/api/wishlist/{productId:guid}", RemoveAsync).RequireAuthorization("Customer");
        endpoints.MapGet("/api/favorites", GetAsync).RequireAuthorization("Customer");
        endpoints.MapPost("/api/favorites", AddAsync).RequireAuthorization("Customer");
        endpoints.MapDelete("/api/favorites/{productId:guid}", RemoveAsync).RequireAuthorization("Customer");
        return endpoints;
    }

    private static CustomerId UserId(ClaimsPrincipal user) => CustomerId.From(Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException()));
    private static async Task<IResult> GetAsync(IEngagementDbContext db, ClaimsPrincipal user, CancellationToken ct) => Results.Ok(await db.Query<CustomerFavorite>().Where(x => x.UserId == UserId(user)).OrderByDescending(x => x.CreatedAt).Select(x => x.ProductId.Value).ToListAsync(ct));
    private static async Task<IResult> AddAsync(IEngagementDbContext db, ClaimsPrincipal user, FavoriteRequest request, CancellationToken ct)
    {
        var userId = UserId(user); var productId = CatalogProductId.From(request.ProductId);
        if (!await db.Query<CustomerFavorite>().AnyAsync(x => x.UserId == userId && x.ProductId == productId, ct)) db.Set<CustomerFavorite>().Add(CustomerFavorite.Create(userId, productId));
        await db.SaveChangesAsync(ct); return await GetAsync(db, user, ct);
    }
    private static async Task<IResult> RemoveAsync(IEngagementDbContext db, ClaimsPrincipal user, Guid productId, CancellationToken ct)
    {
        var item = await db.Set<CustomerFavorite>().SingleOrDefaultAsync(x => x.UserId == UserId(user) && x.ProductId == CatalogProductId.From(productId), ct);
        if (item is not null) { db.Set<CustomerFavorite>().Remove(item); await db.SaveChangesAsync(ct); }
        return await GetAsync(db, user, ct);
    }
}

internal sealed record FavoriteRequest(Guid ProductId);
