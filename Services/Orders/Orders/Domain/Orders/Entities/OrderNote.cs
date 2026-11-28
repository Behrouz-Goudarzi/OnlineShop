using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;

namespace OnlineShop.Services.Orders.Domain.Orders.Entities;

/// <summary>
/// One append-only row of the order's history (§6). The customer tracking page and the back-office
/// order detail read the same list, so both always agree on what happened and when.
/// </summary>
internal sealed class OrderTimelineEntry : Entity<OrderTimelineId>
{
    private OrderTimelineEntry(OrderTimelineKind kind, OrderStatus? from, OrderStatus? to, string actor,
        string? note, DateTimeOffset occurredAt) : base(OrderTimelineId.New())
    {
        Kind = kind;
        FromStatus = from;
        ToStatus = to;
        Actor = actor;
        Note = note;
        OccurredAt = occurredAt;
    }

    private OrderTimelineEntry() : base(default) { Actor = string.Empty; }

    public OrderTimelineKind Kind { get; private set; }
    public OrderStatus? FromStatus { get; private set; }
    public OrderStatus? ToStatus { get; private set; }
    /// <summary>Who did it: a user id, or <c>system</c> for a background job.</summary>
    public string Actor { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    internal static OrderTimelineEntry Create(OrderTimelineKind kind, OrderStatus? from, OrderStatus? to, string actor,
        string? note, DateTimeOffset occurredAt)
    {
        if (string.IsNullOrWhiteSpace(actor)) actor = "system";
        return new OrderTimelineEntry(kind, from, to, actor.Trim().Length > 128 ? actor.Trim()[..128] : actor.Trim(),
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(), occurredAt);
    }
}

/// <summary>A free-text note an admin leaves on an order. Notes are never edited or deleted.</summary>
internal sealed class OrderNote : Entity<OrderNoteId>
{
    private OrderNote(string text, string author, DateTimeOffset createdAt) : base(OrderNoteId.New())
    {
        Text = text;
        Author = author;
        CreatedAt = createdAt;
    }

    private OrderNote() : base(default) { Text = string.Empty; Author = string.Empty; }

    public string Text { get; private set; }
    public string Author { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    internal static OrderNote Create(string text, string author, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException(ErrorCodes.OrderNoteInvalid, "متن یادداشت خالی است.", 400);
        var trimmed = text.Trim();
        if (trimmed.Length > 2000)
            throw new DomainException(ErrorCodes.OrderNoteInvalid, "متن یادداشت حداکثر ۲۰۰۰ کاراکتر است.", 400);
        return new OrderNote(trimmed, string.IsNullOrWhiteSpace(author) ? "system" : author.Trim(), createdAt);
    }
}
