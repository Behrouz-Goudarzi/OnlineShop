using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Shipping.Domain.Zones;

namespace OnlineShop.Services.Shipping.Persistence.Configurations.Zones;

internal sealed class ShippingZoneConfiguration : IEntityTypeConfiguration<ShippingZone>
{
    public void Configure(EntityTypeBuilder<ShippingZone> builder)
    {
        builder.ToTable("ShippingZones", "Shipping");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Province).HasMaxLength(120);
        builder.Property(x => x.City).HasMaxLength(120);
        builder.HasIndex(x => x.Code).IsUnique();
    }
}
