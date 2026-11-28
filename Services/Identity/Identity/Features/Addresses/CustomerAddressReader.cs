using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Identity.Domain.Addresses;
using OnlineShop.Services.Identity.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Identity.Features.Addresses;

internal sealed class CustomerAddressReader(IdentityDbContext db) : ICustomerAddressReader
{
    public async Task<CustomerAddressSnapshot?> GetAsync(Guid addressId, Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (addressId == Guid.Empty || userId == Guid.Empty) return null;
        var address = await db.Set<CustomerAddress>().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == addressId && item.UserId == userId, cancellationToken);
        return address is null ? null : ToSnapshot(address);
    }

    public async Task<IReadOnlyList<CustomerAddressSnapshot>> ListAsync(Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty) return [];
        var rows = await db.Set<CustomerAddress>().AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.IsDefault)
            .ThenBy(item => item.City)
            .Select(item => new CustomerAddressSnapshot(item.Id, item.UserId, item.ReceiverName, item.Phone,
                item.Province, item.City, item.PostalCode, item.Line1, item.Note, item.IsDefault))
            .ToListAsync(cancellationToken);
        return rows;
    }

    private static CustomerAddressSnapshot ToSnapshot(CustomerAddress address) =>
        new(address.Id, address.UserId, address.ReceiverName, address.Phone, address.Province, address.City,
            address.PostalCode, address.Line1, address.Note, address.IsDefault);
}
