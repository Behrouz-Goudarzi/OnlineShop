using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Promotions.Persistence;

public sealed class PromotionsDbContext(DbContextOptions<PromotionsDbContext> options)
    : EfDbContext(options), IPromotionsDbContext
{
    internal DbSet<Coupon> Coupons => Set<Coupon>();
    internal DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PromotionsDbContext).Assembly);
}
