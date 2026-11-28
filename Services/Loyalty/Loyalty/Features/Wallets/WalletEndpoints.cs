using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Loyalty.Features.Wallets;

internal sealed record WalletTransactionRow(Guid Id, decimal Amount, string Kind, string Reason, string Reference,
    DateTimeOffset CreatedAt);

internal sealed record WalletView(decimal Balance, string Currency, IReadOnlyList<WalletTransactionRow> Transactions);

internal sealed record WalletMoveRequest(decimal Amount, string? Reason, string? Reference);

/// <summary>
/// D-36: the customer reads their own wallet; the back office may credit or debit it with a key, and
/// every movement is visible in the ledger. There is no route that lets a customer move their own
/// balance — money enters through a refund or an admin credit.
/// </summary>
internal static class WalletEndpoints
{
    internal static IEndpointRouteBuilder MapWalletEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var customer = endpoints.MapGroup("/api/wallet").RequireAuthorization("CustomerOrBackOffice");
        customer.MapGet("", GetMineAsync).WithName("GetMyWallet");
        customer.MapGet("/transactions", ListMineAsync).WithName("ListMyWalletTransactions");

        var admin = endpoints.MapGroup("/api/admin/wallets").RequireAuthorization("BackOffice");
        admin.MapGet("/{userId:guid}", GetForUserAsync).WithName("GetCustomerWallet");
        admin.MapPost("/{userId:guid}/credit", CreditAsync).WithName("CreditWallet");
        admin.MapPost("/{userId:guid}/debit", DebitAsync).WithName("DebitWallet");
        return endpoints;
    }

    private static async Task<IResult> GetMineAsync(ClaimsPrincipal principal, LoyaltyDbContext db,
        IWalletService wallets, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        return Results.Ok(await BuildAsync(userId.Value, db, wallets, 20, cancellationToken));
    }

    private static async Task<IResult> ListMineAsync(ClaimsPrincipal principal, LoyaltyDbContext db,
        IWalletService wallets, int? take, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        return Results.Ok(await BuildAsync(userId.Value, db, wallets, Math.Clamp(take ?? 50, 1, 200), cancellationToken));
    }

    private static async Task<IResult> GetForUserAsync(Guid userId, LoyaltyDbContext db, IWalletService wallets,
        int? take, CancellationToken cancellationToken) =>
        Results.Ok(await BuildAsync(userId, db, wallets, Math.Clamp(take ?? 100, 1, 500), cancellationToken));

    private static async Task<IResult> CreditAsync(Guid userId, WalletMoveRequest request, HttpRequest httpRequest,
        WalletService wallets, CancellationToken cancellationToken)
    {
        var key = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
            return Results.Problem("هدر Idempotency-Key الزامی است.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });
        var result = await wallets.CreditManualAsync(userId, request.Amount, request.Reason ?? "واریز دستی",
            request.Reference ?? string.Empty, key, cancellationToken);
        return result.Succeeded
            ? Results.Ok(new { balance = result.Balance })
            : Results.Problem(result.Message, statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    private static async Task<IResult> DebitAsync(Guid userId, WalletMoveRequest request, HttpRequest httpRequest,
        WalletService wallets, CancellationToken cancellationToken)
    {
        var key = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
            return Results.Problem("هدر Idempotency-Key الزامی است.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });
        var result = await wallets.DebitManualAsync(userId, request.Amount, request.Reason ?? "برداشت دستی",
            request.Reference ?? string.Empty, key, cancellationToken);
        if (result.Succeeded) return Results.Ok(new { balance = result.Balance });
        return Results.Problem(result.Message,
            statusCode: result.ErrorCode == ErrorCodes.WalletInsufficientBalance
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    private static async Task<WalletView> BuildAsync(Guid userId, LoyaltyDbContext db, IWalletService wallets,
        int take, CancellationToken cancellationToken)
    {
        var balance = await wallets.GetBalanceAsync(userId, cancellationToken);
        var rows = await db.Set<WalletTransaction>().AsNoTracking()
            .Where(row => row.UserId == userId)
            .OrderByDescending(row => row.CreatedAt)
            .Take(take)
            .Select(row => new WalletTransactionRow(row.Id, row.Amount, row.Kind.ToString(), row.Reason,
                row.Reference, row.CreatedAt))
            .ToListAsync(cancellationToken);
        return new WalletView(balance, "IRR", rows);
    }

    private static Guid? UserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
