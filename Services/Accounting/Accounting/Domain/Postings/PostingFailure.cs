using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Postings;

/// <summary>
/// A sale whose journal entry could not be written (for example a missing posting account). The
/// invoice still exists, so the money is documented; the reconciliation screen lists the failure and
/// lets an admin retry it after fixing the chart of accounts (§7).
/// </summary>
internal sealed class PostingFailure : Entity<PostingFailureId>
{
    private PostingFailure(Guid invoiceId, Guid orderId, string reason, DateTimeOffset createdAt) : base(PostingFailureId.New())
    {
        InvoiceId = invoiceId;
        OrderId = orderId;
        Reason = reason;
        CreatedAt = createdAt;
    }

    private PostingFailure() : base(default) { Reason = string.Empty; }

    public Guid InvoiceId { get; private set; }
    public Guid OrderId { get; private set; }
    public string Reason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public bool IsResolved => ResolvedAt is not null;

    internal static PostingFailure Record(Guid invoiceId, Guid orderId, string reason, DateTimeOffset createdAt) =>
        new(invoiceId, orderId, string.IsNullOrWhiteSpace(reason) ? "unknown" : reason.Trim(), createdAt);

    internal void Resolve(DateTimeOffset now) => ResolvedAt = now;
}
