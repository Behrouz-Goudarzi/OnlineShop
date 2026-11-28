using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Accounting.Domain.Invoices;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Postings;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Accounting.Features.Invoices;
using OnlineShop.Services.Accounting.Persistence;

namespace OnlineShop.Services.Accounting.Features.Postings;

internal sealed record PostingFailureRow(Guid Id, Guid InvoiceId, Guid OrderId, string Reason, DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt);

internal sealed record PostingMismatchRow(Guid InvoiceId, string Number, Guid OrderId, string CustomerName,
    decimal Total, DateTimeOffset IssuedAt);

internal sealed record ReconciliationResponse(int PostingFailures, int InvoicesWithoutPosting,
    IReadOnlyList<PostingFailureRow> Failures, IReadOnlyList<PostingMismatchRow> Mismatches);

/// <summary>
/// §7 reconciliation: invoices whose journal entry could not be written, plus invoices with no entry
/// at all. An admin fixes the chart of accounts and retries; the retry is idempotent per invoice.
/// </summary>
internal static class ReconciliationEndpoints
{
    /// <summary>How many recent invoices the mismatch scan looks at. Keeps the query bounded.</summary>
    private const int MismatchScanLimit = 500;

    internal static IEndpointRouteBuilder MapReconciliationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/accounting/postings").RequireAuthorization("BackOffice");
        admin.MapGet("", GetAsync).WithName("GetPostingReconciliation");
        admin.MapPost("/{failureId:guid}/retry", RetryAsync).WithName("RetryPosting");
        return endpoints;
    }

    private static async Task<IResult> GetAsync(AccountingDbContext db, CancellationToken cancellationToken)
    {
        var failures = await db.Set<PostingFailure>()
            .Where(failure => failure.ResolvedAt == null)
            .OrderBy(failure => failure.CreatedAt)
            .Select(failure => new PostingFailureRow(failure.Id.Value, failure.InvoiceId, failure.OrderId,
                failure.Reason, failure.CreatedAt, failure.ResolvedAt))
            .ToListAsync(cancellationToken);

        // The strongly typed invoice id goes through a value converter, so neither a correlated
        // subquery nor Contains over it translates. Both sides are read as plain Guids and the
        // difference is taken in memory; the invoice projection is capped so the query stays bounded.
        var postedIds = (await db.Set<JournalEntry>()
                .Where(entry => entry.Source == "invoice" && entry.SourceId != null)
                .Select(entry => entry.SourceId!.Value)
                .ToListAsync(cancellationToken))
            .ToHashSet();
        var recentInvoices = await db.Set<Invoice>()
            .OrderByDescending(invoice => invoice.IssuedAt)
            .Take(MismatchScanLimit)
            .Select(invoice => new PostingMismatchRow(invoice.Id.Value, invoice.Number, invoice.OrderId,
                invoice.CustomerName, invoice.Total, invoice.IssuedAt))
            .ToListAsync(cancellationToken);
        var mismatches = recentInvoices
            .Where(invoice => !postedIds.Contains(invoice.InvoiceId))
            .Take(200)
            .ToList();

        return Results.Ok(new ReconciliationResponse(failures.Count, mismatches.Count, failures, mismatches));
    }

    /// <summary>
    /// Re-runs the sale posting for one invoice. It is safe to press twice: the entry is looked up by
    /// its source invoice before anything is written.
    /// </summary>
    private static async Task<IResult> RetryAsync(Guid failureId, AccountingDbContext db, SalesInvoiceService invoices,
        CancellationToken cancellationToken)
    {
        var failure = await db.Set<PostingFailure>()
            .FirstOrDefaultAsync(item => item.Id == PostingFailureId.From(failureId), cancellationToken);
        if (failure is null) return Results.NotFound();
        if (failure.ResolvedAt is not null) return Results.Ok(new { resolved = true, alreadyResolved = true });

        var invoice = await db.Set<Invoice>().Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == InvoiceId.From(failure.InvoiceId), cancellationToken);
        if (invoice is null) return Results.NotFound();

        var posted = await db.Set<JournalEntry>()
            .AnyAsync(entry => entry.Source == "invoice" && entry.SourceId == invoice.Id.Value, cancellationToken);
        if (!posted)
        {
            // Serializable, like the issue path: the journal number must not be handed out twice.
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken);
            await invoices.PostInvoiceAsync(invoice, DateOnly.FromDateTime(invoice.IssuedAt.UtcDateTime), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var stillFailing = await db.Set<PostingFailure>()
            .AnyAsync(item => item.Id == failure.Id && item.ResolvedAt == null, cancellationToken);
        if (stillFailing) return Results.Conflict(new { code = "accounting.posting_failed", message = "ثبت سند همچنان ناموفق است؛ سرفصل‌ها را بررسی کنید." });

        failure.Resolve(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { resolved = true, alreadyResolved = false });
    }
}
