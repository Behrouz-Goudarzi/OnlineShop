using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Payments.Domain.Channels.Enumerations;
namespace OnlineShop.Services.Payments.Domain.Channels;
internal sealed class PaymentChannel : AggregateRoot<Guid>
{
    private PaymentChannel(Guid id, string name, PaymentChannelKind kind, string? provider, string? terminalName, Guid accountingAccountId) : base(id) { Name=name.Trim(); Kind=kind; Provider=provider?.Trim(); TerminalName=terminalName?.Trim(); AccountingAccountId=accountingAccountId; }
    private PaymentChannel() : base(Guid.Empty) { Name=string.Empty; }
    public string Name { get; private set; }
    public PaymentChannelKind Kind { get; private set; }
    public string? Provider { get; private set; }
    public string? TerminalName { get; private set; }
    public Guid AccountingAccountId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public static PaymentChannel Create(string name, PaymentChannelKind kind, string? provider, string? terminalName, Guid accountingAccountId) => new(Guid.NewGuid(), name, kind, provider, terminalName, accountingAccountId);
}
