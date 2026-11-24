using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;

namespace OnlineShop.Services.Shipping.Persistence.Configurations.Zones;

internal sealed class ShippingZoneMethodConfiguration : IEntityTypeConfiguration<ShippingZoneMethod>
{
    public void Configure(EntityTypeBuilder<ShippingZoneMethod> builder)
    {
        builder.ToTable("ShippingZoneMethods", "Shipping");
        builder.HasKey(x => new { x.ZoneId, x.MethodId });
        builder.HasOne<ShippingZone>().WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ShippingMethod>().WithMany().HasForeignKey(x => x.MethodId).OnDelete(DeleteBehavior.Cascade);
    }
}
