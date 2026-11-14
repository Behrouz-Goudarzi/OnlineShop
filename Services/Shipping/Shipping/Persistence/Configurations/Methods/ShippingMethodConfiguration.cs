using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Shipping.Domain.Methods;

namespace OnlineShop.Services.Shipping.Persistence.Configurations.Methods;

internal sealed class ShippingMethodConfiguration : IEntityTypeConfiguration<ShippingMethod>
{
    public void Configure(EntityTypeBuilder<ShippingMethod> builder)
    {
        builder.ToTable("ShippingMethods", "Shipping");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.DeliveryType).HasConversion<int>();
        builder.Property(x => x.BaseFee).HasPrecision(18, 2);
        builder.Property(x => x.FreeOverAmount).HasPrecision(18, 2);
        builder.HasIndex(x => x.Code).IsUnique();
    }
}
