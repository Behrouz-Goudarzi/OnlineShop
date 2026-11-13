using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Shared.Seedwork.ValueObjects;
namespace OnlineShop.Services.Orders.Persistence.Configurations;
internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", "Orders"); builder.HasKey(x => x.Id); builder.Property(x => x.Id).HasConversion(x => x.Value, x => new OrderId(x)).ValueGeneratedNever();
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CustomerId);
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.PaymentExpiresAt);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128);
        builder.Property(x => x.PaymentChannelId).HasConversion(x => x!.Value.Value, x => new PaymentChannelId(x));
        builder.Property(x => x.ShippingMethodId);
        builder.Property(x => x.ShippingZoneId);
        builder.Property(x => x.DeliverySlotId);
        builder.Property(x => x.ShippingFee).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Currency).HasConversion(x => x.Code, x => Currency.FromCode(x)).HasMaxLength(3).IsRequired().HasDefaultValue(Currency.IRR);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(x => new { x.Status, x.CreatedAt });
        builder.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        builder.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("OrderLines", "Orders"); builder.HasKey(x => x.Id); builder.Property(x => x.Id).HasConversion(x => x.Value, x => new OrderLineId(x)).ValueGeneratedNever();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired(); builder.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired(); builder.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired(); builder.Property(x => x.DiscountPercent).HasPrecision(5, 2).IsRequired();
        builder.Property<OrderId>("OrderId").HasConversion(x => x.Value, x => new OrderId(x)).IsRequired(); builder.HasIndex("OrderId", nameof(OrderLine.ProductId));
    }
}
