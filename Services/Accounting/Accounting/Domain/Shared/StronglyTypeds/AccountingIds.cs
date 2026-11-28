using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

internal readonly record struct AccountId(Guid Value) : IStronglyTypedId<Guid>
{
    public static AccountId New() => new(Guid.NewGuid());
    public static AccountId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Account ID is required.", nameof(value)) : new(value);
}

internal readonly record struct JournalEntryId(Guid Value) : IStronglyTypedId<Guid>
{
    public static JournalEntryId New() => new(Guid.NewGuid());
}

internal readonly record struct JournalLineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static JournalLineId New() => new(Guid.NewGuid());
}

internal readonly record struct InvoiceId(Guid Value) : IStronglyTypedId<Guid>
{
    public static InvoiceId New() => new(Guid.NewGuid());
    public static InvoiceId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Invoice ID is required.", nameof(value)) : new(value);
}

internal readonly record struct InvoiceLineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static InvoiceLineId New() => new(Guid.NewGuid());
}

internal readonly record struct FiscalPeriodId(Guid Value) : IStronglyTypedId<Guid>
{
    public static FiscalPeriodId New() => new(Guid.NewGuid());
    public static FiscalPeriodId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Fiscal period ID is required.", nameof(value)) : new(value);
}

internal readonly record struct PostingFailureId(Guid Value) : IStronglyTypedId<Guid>
{
    public static PostingFailureId New() => new(Guid.NewGuid());
    public static PostingFailureId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Posting failure ID is required.", nameof(value)) : new(value);
}
