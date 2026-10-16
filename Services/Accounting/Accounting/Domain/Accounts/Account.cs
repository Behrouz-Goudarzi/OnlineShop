using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Accounting.Domain.Accounts.Enumerations;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Accounts;

internal sealed class Account : AggregateRoot<AccountId>
{
    private Account(AccountId id, string code, string name, AccountType type, AccountId? parentId) : base(id)
    {
        Change(code, name, type, parentId);
    }

    private Account() : base(default) { Code = string.Empty; Name = string.Empty; }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public AccountType Type { get; private set; }
    public AccountId? ParentId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Account Create(string code, string name, AccountType type, AccountId? parentId = null) =>
        new(AccountId.New(), code, name, type, parentId);

    public void Change(string code, string name, AccountType type, AccountId? parentId = null)
    {
        Code = string.IsNullOrWhiteSpace(code) ? throw new ArgumentException("Account code is required.", nameof(code)) : code.Trim();
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Account name is required.", nameof(name)) : name.Trim();
        Type = type;
        ParentId = parentId;
    }

    public void Deactivate() => IsActive = false;
}
