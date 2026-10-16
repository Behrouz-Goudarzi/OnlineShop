using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Accounting.Domain.Accounts.Enumerations;

namespace OnlineShop.Services.Accounting.Domain.Accounts;

internal sealed class Account : AggregateRoot<Guid>
{
    private Account(Guid id, string code, string name, AccountType type, Guid? parentId) : base(id)
    {
        Change(code, name, type, parentId);
    }

    private Account() : base(Guid.Empty) { Code = string.Empty; Name = string.Empty; }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public AccountType Type { get; private set; }
    public Guid? ParentId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Account Create(string code, string name, AccountType type, Guid? parentId = null) =>
        new(Guid.NewGuid(), code, name, type, parentId);

    public void Change(string code, string name, AccountType type, Guid? parentId = null)
    {
        Code = string.IsNullOrWhiteSpace(code) ? throw new ArgumentException("Account code is required.", nameof(code)) : code.Trim();
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Account name is required.", nameof(name)) : name.Trim();
        Type = type;
        ParentId = parentId;
    }

    public void Deactivate() => IsActive = false;
}
