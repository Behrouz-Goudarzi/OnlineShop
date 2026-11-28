using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Loyalty.Domain.AbandonedCarts;

namespace OnlineShop.Services.Loyalty.Persistence.Configurations;

internal sealed class AbandonedCartConfiguration : IEntityTypeConfiguration<AbandonedCart>
{
    public void Configure(EntityTypeBuilder<AbandonedCart> builder)
    {
        builder.ToTable("AbandonedCarts", "Loyalty");
        builder.HasKey(cart => cart.Id);
        builder.Property(cart => cart.Id).ValueGeneratedNever();
        builder.Property(cart => cart.CartId).HasMaxLength(128).IsRequired();
        builder.HasIndex(cart => cart.CartId).IsUnique();
        builder.Property(cart => cart.Value).HasPrecision(18, 2).IsRequired();
        builder.Property(cart => cart.Status).HasConversion<int>().IsRequired();
        builder.Property(cart => cart.LastActivityAt).IsRequired();
        builder.Property(cart => cart.CreatedAt).IsRequired();
        builder.HasIndex(cart => new { cart.Status, cart.LastActivityAt });
    }
}
