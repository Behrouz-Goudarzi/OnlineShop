using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Loyalty.Domain.GiftCards;
using OnlineShop.Services.Loyalty.Domain.GiftCards.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Loyalty.Features.GiftCards;

internal sealed record IssueGiftCardRequest(string? Code, decimal Amount, DateTimeOffset? ExpiresAt);

internal sealed record GiftCardRow(Guid Id, string Code, decimal InitialAmount, decimal Balance, string Currency,
    string Status, DateTimeOffset? ExpiresAt, DateTimeOffset CreatedAt);

internal sealed record RedeemGiftCardRequest(string Code, Guid OrderId, decimal Amount);

/// <summary>
/// D-37: the shop issues a card, the customer may look one up by its code, and a spend is a
/// conditional update keyed by <c>Idempotency-Key</c> so a retried checkout cannot spend twice.
/// </summary>
internal static class GiftCardEndpoints
{
    internal static IEndpointRouteBuilder MapGiftCardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin/gift-cards").RequireAuthorization("BackOffice");
        admin.MapPost("", IssueAsync).WithName("IssueGiftCard");
        admin.MapGet("", ListAsync).WithName("ListGiftCards");
        admin.MapPost("/{id:guid}/disable", DisableAsync).WithName("DisableGiftCard");
        admin.MapPost("/{id:guid}/enable", EnableAsync).WithName("EnableGiftCard");

        var customer = endpoints.MapGroup("/api/gift-cards").RequireAuthorization("CustomerOrBackOffice");
        // A code lookup is a guessable-secret oracle, so both reading and spending a card are
        // throttled per IP to slow code enumeration (§12).
        customer.MapGet("/{code}", LookupAsync).WithName("LookupGiftCard").RequireRateLimiting("public-write");
        customer.MapPost("/redeem", RedeemAsync).WithName("RedeemGiftCard").RequireRateLimiting("public-write");
        return endpoints;
    }

    private static async Task<IResult> IssueAsync(IssueGiftCardRequest request, LoyaltyDbContext db,
        CancellationToken cancellationToken)
    {
        var code = string.IsNullOrWhiteSpace(request.Code) ? NewCode() : GiftCard.Normalize(request.Code);
        if (await db.Set<GiftCard>().AnyAsync(card => card.Code == code, cancellationToken))
            return Results.Problem("این کد کارت هدیه قبلاً استفاده شده است.", statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "giftcard.code_taken" });
        var card = GiftCard.Issue(code, request.Amount, "IRR", request.ExpiresAt, DateTimeOffset.UtcNow);
        db.Set<GiftCard>().Add(card);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/admin/gift-cards/{card.Id}", ToRow(card));
    }

    private static async Task<IResult> ListAsync(LoyaltyDbContext db, string? status, int? skip, int? take,
        CancellationToken cancellationToken)
    {
        var query = db.Set<GiftCard>().AsNoTracking();
        if (Enum.TryParse<GiftCardStatus>(status, true, out var parsed))
            query = query.Where(card => card.Status == parsed);
        var rows = await query.OrderByDescending(card => card.CreatedAt)
            .Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(take ?? 50, 1, 200))
            .Select(card => new GiftCardRow(card.Id, card.Code, card.InitialAmount, card.Balance, card.Currency,
                card.Status.ToString(), card.ExpiresAt, card.CreatedAt))
            .ToListAsync(cancellationToken);
        return Results.Ok(rows);
    }

    private static async Task<IResult> DisableAsync(Guid id, LoyaltyDbContext db, CancellationToken cancellationToken)
    {
        var card = await db.Set<GiftCard>().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (card is null) return Results.NotFound();
        card.Disable();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToRow(card));
    }

    private static async Task<IResult> EnableAsync(Guid id, LoyaltyDbContext db, CancellationToken cancellationToken)
    {
        var card = await db.Set<GiftCard>().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (card is null) return Results.NotFound();
        card.Enable(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToRow(card));
    }

    private static async Task<IResult> LookupAsync(string code, GiftCardService cards,
        CancellationToken cancellationToken)
    {
        var card = await cards.FindAsync(code, cancellationToken);
        return card is null ? Results.NotFound() : Results.Ok(card);
    }

    private static async Task<IResult> RedeemAsync(RedeemGiftCardRequest request, HttpRequest httpRequest,
        GiftCardService cards, LoyaltyDbContext db, CancellationToken cancellationToken)
    {
        var key = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
            return Results.Problem("هدر Idempotency-Key الزامی است.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });
        var card = await cards.FindAsync(request.Code, cancellationToken);
        if (card is null) return Results.NotFound();
        var spend = await cards.SpendAsync(card.Id, request.OrderId, request.Amount, key, cancellationToken);
        if (!spend.Succeeded)
        {
            // A card that is disabled, expired or short of money is a state conflict, not a bad request.
            var conflict = spend.ErrorCode is ErrorCodes.WalletInsufficientBalance or "giftcard.disabled"
                or "giftcard.expired";
            return Results.Problem(spend.Message,
                statusCode: conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = spend.ErrorCode });
        }
        _ = db;
        return Results.Ok(new { balance = spend.Balance });
    }

    private static string NewCode()
    {
        // A readable code: no 0/O or 1/I, so a customer can read it off a card without guessing.
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var random = Random.Shared;
        return string.Create(12, alphabet, (span, chars) =>
        {
            for (var index = 0; index < span.Length; index++) span[index] = chars[random.Next(chars.Length)];
        });
    }

    private static GiftCardRow ToRow(GiftCard card) =>
        new(card.Id, card.Code, card.InitialAmount, card.Balance, card.Currency, card.Status.ToString(),
            card.ExpiresAt, card.CreatedAt);
}
