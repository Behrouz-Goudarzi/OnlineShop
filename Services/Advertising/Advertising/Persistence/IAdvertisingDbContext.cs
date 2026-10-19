using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Advertising.Domain;

namespace OnlineShop.Services.Advertising.Persistence;

public interface IAdvertisingDbContext
{
    DbSet<Campaign> Campaigns { get; }
    DbSet<AdvertisingPolicy> Policies { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
