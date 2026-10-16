using OnlineShop.Services.Payments.Domain.Channels.Enumerations;
namespace OnlineShop.Services.Payments.Features.Channels.Commands.CreatePaymentChannel;
internal sealed record CreatePaymentChannelRequest(string Name, PaymentChannelKind Kind, string? Provider, string? TerminalName, Guid AccountingAccountId);
