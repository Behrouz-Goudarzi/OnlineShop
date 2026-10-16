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
