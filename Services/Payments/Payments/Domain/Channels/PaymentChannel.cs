using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Payments.Domain.Channels.Enumerations;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
namespace OnlineShop.Services.Payments.Domain.Channels;
internal sealed class PaymentChannel : AggregateRoot<PaymentChannelId>
{
    private PaymentChannel(PaymentChannelId id, string name, PaymentChannelKind kind, string? provider, string? terminalName, AccountingAccountId accountingAccountId) : base(id) { Rename(name); Kind=kind; Provider=NormalizeOptional(provider); TerminalName=NormalizeOptional(terminalName); AccountingAccountId=accountingAccountId; }
    private PaymentChannel() : base(default) { Name=string.Empty; }
    public string Name { get; private set; } = string.Empty;
    public PaymentChannelKind Kind { get; private set; }
    public string? Provider { get; private set; }
    public string? TerminalName { get; private set; }
    public AccountingAccountId AccountingAccountId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public static PaymentChannel Create(string name, PaymentChannelKind kind, string? provider, string? terminalName, AccountingAccountId accountingAccountId) => new(PaymentChannelId.New(), name, kind, provider, terminalName, accountingAccountId);
    public void Rename(string name) => Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Payment channel name is required.", nameof(name)) : name.Trim();
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
