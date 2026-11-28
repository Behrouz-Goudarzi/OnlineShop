using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;

namespace OnlineShop.Services.Shipping.Persistence.Configurations.DeliverySlots;

internal sealed class DeliverySlotLoadConfiguration : IEntityTypeConfiguration<DeliverySlotLoad>
{
    public void Configure(EntityTypeBuilder<DeliverySlotLoad> builder)
    {
        builder.ToTable("DeliverySlotLoads", "Shipping");
        // The pair is the key: one row per slot per date, so the conditional update locks one row.
        builder.HasKey(x => new { x.SlotId, x.Date });
        builder.Property(x => x.Capacity).IsRequired();
        builder.Property(x => x.Reserved).IsRequired();
        builder.HasIndex(x => new { x.Date, x.SlotId });
    }
}
