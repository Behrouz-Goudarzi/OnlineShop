using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Orders.Persistence.Configurations.OrderLines;

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("OrderLines", "Orders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new OrderLineId(x)).ValueGeneratedNever();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired();
        builder.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.DiscountPercent).HasPrecision(5, 2).IsRequired();
        // §6: how much of the line left the warehouse and how much was cancelled before shipping.
        builder.Property(x => x.ShippedQuantity).HasPrecision(18, 4).HasDefaultValue(0m).IsRequired();
        builder.Property(x => x.CanceledQuantity).HasPrecision(18, 4).HasDefaultValue(0m).IsRequired();
        // D-04: the tax rate and amount the pricing engine used, so an old invoice keeps its tax.
        builder.Property(x => x.TaxRate).HasPrecision(9, 6).HasDefaultValue(0m).IsRequired();
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2).HasDefaultValue(0m).IsRequired();
        // D-06: the return policy snapshot, so a later catalog edit cannot change an old order.
        builder.Property(x => x.NonReturnable).HasDefaultValue(false).IsRequired();
        builder.Property<OrderId>("OrderId").HasConversion(x => x.Value, x => new OrderId(x)).IsRequired();
        builder.HasIndex("OrderId", nameof(OrderLine.ProductId));
    }
}
