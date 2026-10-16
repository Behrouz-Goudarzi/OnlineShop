using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Channels;
using OnlineShop.Services.Payments.Domain.Channels.Enumerations;
namespace OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannels;
internal sealed record PaymentChannelItem(Guid Id,string Name,string Kind,string? Provider,string? TerminalName,Guid AccountingAccountId);
internal static class GetPaymentChannelsHandler { internal static async Task<IReadOnlyList<PaymentChannelItem>> HandleAsync(IPaymentsDbContext db,CancellationToken ct){var rows=await db.Query<PaymentChannel>().Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new{x.Id,x.Name,Kind=(int)x.Kind,x.Provider,x.TerminalName,x.AccountingAccountId}).ToListAsync(ct);return rows.Select(x=>new PaymentChannelItem(x.Id.Value,x.Name,((PaymentChannelKind)x.Kind).ToString(),x.Provider,x.TerminalName,x.AccountingAccountId.Value)).ToArray();} }
