using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Payments.Domain.Transactions;

namespace OnlineShop.Services.Payments.Persistence.Configurations;

internal sealed class PaymentStartAttemptConfiguration : IEntityTypeConfiguration<PaymentStartAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentStartAttempt> builder)
    {
        builder.ToTable("PaymentStartAttempts", "Payments");
        builder.HasKey(attempt => attempt.Id);
        builder.Property(attempt => attempt.Id).ValueGeneratedNever();
        builder.Property(attempt => attempt.OrderId).IsRequired();
        builder.Property(attempt => attempt.ChannelId).IsRequired();
        builder.Property(attempt => attempt.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(attempt => attempt.Currency).HasMaxLength(3).IsRequired();
        builder.Property(attempt => attempt.Status).HasConversion<int>().IsRequired();
        builder.Property(attempt => attempt.GatewayToken).HasMaxLength(128);
        builder.Property(attempt => attempt.RedirectUrl).HasMaxLength(2048);
        builder.Property(attempt => attempt.IdempotencyKey)
            .HasMaxLength(128)
            .UseCollation("Latin1_General_100_BIN2");
        builder.Property(attempt => attempt.CreatedAt).IsRequired();
        builder.HasIndex(attempt => attempt.OrderId)
            .IsUnique()
            .HasFilter("[Status] IN (1, 2, 3)");
        builder.HasIndex(attempt => new { attempt.OrderId, attempt.IdempotencyKey })
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
