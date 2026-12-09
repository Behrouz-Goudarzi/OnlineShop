using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;

namespace OnlineShop.Services.Orders.Persistence.Configurations.Orders;

internal sealed class OrderCancellationOperationConfiguration : IEntityTypeConfiguration<OrderCancellationOperation>
{
    public void Configure(EntityTypeBuilder<OrderCancellationOperation> builder)
    {
        builder.ToTable("OrderCancellationOperations", "Orders");
        builder.HasKey(operation => operation.OperationId);
        builder.Property(operation => operation.OrderId)
            .HasConversion(orderId => orderId.Value, value => OrderId.From(value)).IsRequired();
        builder.Property(operation => operation.InitiatedByUserId).IsRequired(false);
        builder.Property(operation => operation.Fingerprint).HasMaxLength(64).IsRequired();
        builder.Property(operation => operation.OrderStatus).HasConversion<int>().IsRequired();
        builder.Property(operation => operation.OrderStatusTitle).HasMaxLength(100).IsRequired();
        builder.Property(operation => operation.CanceledAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(operation => operation.TotalCanceledAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(operation => operation.InventoryRestockConfirmedAt);
        builder.Property(operation => operation.CreatedAt).HasDefaultValueSql("GETUTCDATE()").IsRequired();
        builder.Property(operation => operation.NextAttemptAt);
        builder.Property(operation => operation.AttemptCount).HasDefaultValue(0).IsRequired();
        builder.Property(operation => operation.BlockedAt);
        builder.HasIndex(operation => new { operation.OrderId, operation.RequestKey }).IsUnique();
        builder.HasIndex(operation => new
            { operation.InventoryRestockConfirmedAt, operation.BlockedAt, operation.NextAttemptAt });
        builder.HasOne<Order>().WithMany().HasForeignKey(operation => operation.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(operation => operation.RestockLines).WithOne().HasForeignKey(line => line.OperationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(operation => operation.RestockLines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class OrderCancellationRestockLineConfiguration : IEntityTypeConfiguration<OrderCancellationRestockLine>
{
    public void Configure(EntityTypeBuilder<OrderCancellationRestockLine> builder)
    {
        builder.ToTable("OrderCancellationRestockLines", "Orders");
        builder.HasKey(line => new { line.OperationId, line.ProductId });
        builder.Property(line => line.Quantity).HasPrecision(18, 4).IsRequired();
    }
}
