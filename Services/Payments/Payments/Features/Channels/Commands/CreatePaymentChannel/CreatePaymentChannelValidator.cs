using FluentValidation;
namespace OnlineShop.Services.Payments.Features.Channels.Commands.CreatePaymentChannel;
internal sealed class CreatePaymentChannelValidator : AbstractValidator<CreatePaymentChannelRequest> { public CreatePaymentChannelValidator(){RuleFor(x=>x.Name).NotEmpty().MaximumLength(160);RuleFor(x=>x.Kind).IsInEnum();RuleFor(x=>x.AccountingAccountId).NotEmpty();} }
