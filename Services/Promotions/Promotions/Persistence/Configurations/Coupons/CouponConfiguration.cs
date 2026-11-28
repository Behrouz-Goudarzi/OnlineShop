using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Promotions.Domain.Coupons;

namespace OnlineShop.Services.Promotions.Persistence.Configurations.Coupons;

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("Coupons");
        builder.HasKey(coupon => coupon.Id);
        builder.Property(coupon => coupon.Id)
            .HasConversion(id => id.Value, value => new Domain.Coupons.StronglyTypeds.CouponId(value))
            .ValueGeneratedNever();

        builder.Property(coupon => coupon.Code).HasMaxLength(32).IsRequired();
        builder.Property(coupon => coupon.Kind).HasConversion<int>().IsRequired();
        builder.Property(coupon => coupon.Value).HasPrecision(18, 2).IsRequired();
        builder.Property(coupon => coupon.MinimumSubtotal).HasPrecision(18, 2).IsRequired();
        builder.Property(coupon => coupon.Status).HasConversion<int>().IsRequired();
        builder.Property(coupon => coupon.GlobalLimit).IsRequired();
        builder.Property(coupon => coupon.PerUserLimit).IsRequired();
        builder.Property(coupon => coupon.UsedCount).IsRequired();
        builder.Property(coupon => coupon.IsExclusive).IsRequired();
        builder.Property(coupon => coupon.CreatedAt).IsRequired();
        builder.Property(coupon => coupon.UpdatedAt).IsRequired();
        builder.Property(coupon => coupon.RowVersion).IsRowVersion();

        // Codes are compared case-insensitively because they are normalized to upper case on write.
        builder.HasIndex(coupon => coupon.Code).IsUnique();
    }
}
