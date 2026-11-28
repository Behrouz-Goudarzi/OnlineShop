using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Promotions.Domain.Coupons;

namespace OnlineShop.Services.Promotions.Persistence.Configurations.Coupons;

internal sealed class CouponRedemptionConfiguration : IEntityTypeConfiguration<CouponRedemption>
{
    public void Configure(EntityTypeBuilder<CouponRedemption> builder)
    {
        builder.ToTable("CouponRedemptions");
        builder.HasKey(redemption => redemption.Id);
        builder.Property(redemption => redemption.Id)
            .HasConversion(id => id.Value, value => new Domain.Coupons.StronglyTypeds.CouponRedemptionId(value))
            .ValueGeneratedNever();

        builder.Property(redemption => redemption.CouponId)
            .HasConversion(id => id.Value, value => new Domain.Coupons.StronglyTypeds.CouponId(value))
            .IsRequired();
        builder.Property(redemption => redemption.Code).HasMaxLength(32).IsRequired();
        builder.Property(redemption => redemption.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(redemption => redemption.Status).HasConversion<int>().IsRequired();
        builder.Property(redemption => redemption.CreatedAt).IsRequired();
        builder.Property(redemption => redemption.ReleaseReason).HasMaxLength(128);

        // Idempotency (D-15): one redemption row per coupon per order, whatever the retry count.
        builder.HasIndex(redemption => new { redemption.CouponId, redemption.OrderId }).IsUnique();
        builder.HasIndex(redemption => new { redemption.CouponId, redemption.CustomerId });
        builder.HasIndex(redemption => redemption.OrderId);
    }
}
