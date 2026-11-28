using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;

namespace OnlineShop.Services.Orders.Persistence.Configurations.Orders;

/// <summary>§6: the append-only order history and the admin notes.</summary>
internal sealed class OrderTimelineConfiguration : IEntityTypeConfiguration<OrderTimelineEntry>
{
    public void Configure(EntityTypeBuilder<OrderTimelineEntry> builder)
    {
        builder.ToTable("OrderTimeline", "Orders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new OrderTimelineId(x)).ValueGeneratedNever();
        builder.Property(x => x.Kind).HasConversion<int>().IsRequired();
        builder.Property(x => x.FromStatus).HasConversion<int?>();
        builder.Property(x => x.ToStatus).HasConversion<int?>();
        builder.Property(x => x.Actor).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(2000);
        builder.Property(x => x.OccurredAt).IsRequired();
        builder.Property<OrderId>("OrderId").HasConversion(x => x.Value, x => new OrderId(x)).IsRequired();
        builder.HasIndex("OrderId", nameof(OrderTimelineEntry.OccurredAt));
    }
}

internal sealed class OrderNoteConfiguration : IEntityTypeConfiguration<OrderNote>
{
    public void Configure(EntityTypeBuilder<OrderNote> builder)
    {
        builder.ToTable("OrderNotes", "Orders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new OrderNoteId(x)).ValueGeneratedNever();
        builder.Property(x => x.Text).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Author).HasMaxLength(128).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property<OrderId>("OrderId").HasConversion(x => x.Value, x => new OrderId(x)).IsRequired();
        builder.HasIndex("OrderId", nameof(OrderNote.CreatedAt));
    }
}
