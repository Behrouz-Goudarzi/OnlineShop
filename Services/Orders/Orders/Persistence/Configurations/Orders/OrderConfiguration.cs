using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Orders.Persistence.Configurations.Orders;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", "Orders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new OrderId(x)).ValueGeneratedNever();
        builder.Property(x => x.OrderNumber).ValueGeneratedOnAdd()
            .HasDefaultValueSql("NEXT VALUE FOR [Orders].[OrderNumberSequence]");
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CustomerId);
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.PaymentExpiresAt);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128);
        builder.Property(x => x.RequestFingerprint).HasMaxLength(64);
        builder.Property(x => x.PaymentChannelId).HasConversion(x => x!.Value.Value, x => new PaymentChannelId(x));
        builder.Property(x => x.SettledPaymentTransactionId);
        builder.Property(x => x.ShippingMethodId);
        builder.Property(x => x.ShippingZoneId);
        builder.Property(x => x.DeliverySlotId);
        builder.Property(x => x.ShippingFee).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.OrderDiscount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.CouponId);
        builder.Property(x => x.CouponCode).HasMaxLength(32);
        builder.Property(x => x.DeliveredAt);
        // §6 fulfilment: when the status last changed (SLA), the courier reference and the failure reason.
        builder.Property(x => x.StatusChangedAt).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.Property(x => x.Carrier).HasMaxLength(120);
        builder.Property(x => x.TrackingNumber).HasMaxLength(120);
        builder.Property(x => x.DeliveryFailure).HasConversion<int?>();
        builder.Property(x => x.Currency).HasConversion(x => x.Code, x => Currency.FromCode(x)).HasMaxLength(3).IsRequired().HasDefaultValue(Currency.IRR);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Timeline).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Timeline).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Notes).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Notes).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(x => new { x.Status, x.CreatedAt });
        builder.HasIndex(x => new { x.Status, x.StatusChangedAt });
        builder.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        builder.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
        builder.HasIndex(x => x.OrderNumber).IsUnique();
        builder.HasIndex(x => x.SettledPaymentTransactionId).IsUnique()
            .HasFilter("[SettledPaymentTransactionId] IS NOT NULL");
    }
}
