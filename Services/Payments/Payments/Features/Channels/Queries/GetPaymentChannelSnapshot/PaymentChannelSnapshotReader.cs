using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Channels;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannelSnapshot;

internal sealed class PaymentChannelSnapshotReader(IPaymentsDbContext db) : IPaymentChannelSnapshotReader
{
    public async Task<PaymentChannelSnapshot?> GetAsync(Guid channelId, CancellationToken cancellationToken = default)
    {
        if (channelId == Guid.Empty) return null;
        var id = new PaymentChannelId(channelId);
        var row = await db.Query<PaymentChannel>().AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Name, x.IsActive, x.Kind })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : new PaymentChannelSnapshot(row.Id.Value, row.Name, row.IsActive, row.Kind.ToString());
    }
}
