using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Payments.Domain.Channels;
namespace OnlineShop.Services.Payments.Features.Channels.Commands.CreatePaymentChannel;
internal static class CreatePaymentChannelHandler { internal static async Task<IResult> HandleAsync(CreatePaymentChannelRequest request, IPaymentsDbContext db, CancellationToken ct){var channel=PaymentChannel.Create(request.Name,request.Kind,request.Provider,request.TerminalName,request.AccountingAccountId);db.Set<PaymentChannel>().Add(channel);await db.SaveChangesAsync(ct);return Results.Created($"/api/payments/channels/{channel.Id}",new{channel.Id});} }
