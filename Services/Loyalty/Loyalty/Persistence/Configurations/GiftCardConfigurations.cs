using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Loyalty.Domain.GiftCards;

namespace OnlineShop.Services.Loyalty.Persistence.Configurations;

internal sealed class GiftCardConfiguration : IEntityTypeConfiguration<GiftCard>
{
    public void Configure(EntityTypeBuilder<GiftCard> builder)
    {
        builder.ToTable("GiftCards", "Loyalty");
        builder.HasKey(card => card.Id);
        builder.Property(card => card.Id).ValueGeneratedNever();
        builder.Property(card => card.Code).HasMaxLength(40).IsRequired();
        builder.HasIndex(card => card.Code).IsUnique();
        builder.Property(card => card.InitialAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(card => card.Balance).HasPrecision(18, 2).IsRequired();
        builder.Property(card => card.Currency).HasMaxLength(8).IsRequired();
        builder.Property(card => card.Status).HasConversion<int>().IsRequired();
        builder.Property(card => card.CreatedAt).IsRequired();
    }
}

internal sealed class GiftCardRedemptionConfiguration : IEntityTypeConfiguration<GiftCardRedemption>
{
    public void Configure(EntityTypeBuilder<GiftCardRedemption> builder)
    {
        builder.ToTable("GiftCardRedemptions", "Loyalty");
        builder.HasKey(redemption => redemption.Id);
        builder.Property(redemption => redemption.Id).ValueGeneratedNever();
        builder.Property(redemption => redemption.GiftCardId).IsRequired();
        builder.Property(redemption => redemption.OrderId).IsRequired();
        builder.Property(redemption => redemption.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(redemption => redemption.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(redemption => redemption.CreatedAt).IsRequired();
        builder.HasIndex(redemption => redemption.IdempotencyKey).IsUnique();
        builder.HasIndex(redemption => new { redemption.GiftCardId, redemption.OrderId });
    }
}
