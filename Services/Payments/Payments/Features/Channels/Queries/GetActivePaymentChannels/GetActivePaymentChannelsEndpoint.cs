using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Channels;
using OnlineShop.Services.Payments.Domain.Channels.Enumerations;

namespace OnlineShop.Services.Payments.Features.Channels.Queries.GetActivePaymentChannels;

internal sealed record ActivePaymentChannelItem(Guid Id, string Name, string Kind, string KindTitle, string? Provider);

internal static class GetActivePaymentChannelsEndpoint
{
    internal static IEndpointRouteBuilder MapGetActivePaymentChannelsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        // Checkout needs the list before the customer has anything but a normal account.
        endpoints.MapGet("/api/payments/channels/active", async (IPaymentsDbContext db, CancellationToken ct) =>
        {
            var rows = await db.Query<PaymentChannel>()
                .Where(channel => channel.IsActive
                    && (channel.Provider == null || channel.Provider.ToUpper() != PaymentChannel.SepProvider))
                .OrderBy(channel => channel.Name)
                .Select(channel => new { channel.Id, channel.Name, channel.Kind, channel.Provider })
                .ToListAsync(ct);
            return Results.Ok(rows.Select(row => new ActivePaymentChannelItem(row.Id.Value, row.Name,
                ((PaymentChannelKind)row.Kind).ToString(), KindTitle((PaymentChannelKind)row.Kind), row.Provider)).ToArray());
        }).WithName("GetActivePaymentChannels").AllowAnonymous();
        return endpoints;
    }

    private static string KindTitle(PaymentChannelKind kind) => kind switch
    {
        PaymentChannelKind.OnlineGateway => "درگاه آنلاین",
        PaymentChannelKind.PosCash => "پوز نقدی",
        PaymentChannelKind.PosWelfare => "کالابرگ",
        _ => kind.ToString()
    };
}
