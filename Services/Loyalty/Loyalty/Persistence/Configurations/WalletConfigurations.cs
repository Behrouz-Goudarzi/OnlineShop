using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Loyalty.Domain.Wallets;

namespace OnlineShop.Services.Loyalty.Persistence.Configurations;

internal sealed class WalletAccountConfiguration : IEntityTypeConfiguration<WalletAccount>
{
    public void Configure(EntityTypeBuilder<WalletAccount> builder)
    {
        builder.ToTable("WalletAccounts", "Loyalty");
        builder.HasKey(wallet => wallet.Id);
        builder.Property(wallet => wallet.Id).ValueGeneratedNever();
        builder.Property(wallet => wallet.UserId).IsRequired();
        builder.HasIndex(wallet => wallet.UserId).IsUnique();
        builder.Property(wallet => wallet.Balance).HasPrecision(18, 2).IsRequired();
        builder.Property(wallet => wallet.Currency).HasMaxLength(8).IsRequired();
        builder.Property(wallet => wallet.CreatedAt).IsRequired();
    }
}

internal sealed class WalletTransactionConfiguration : IEntityTypeConfiguration<WalletTransaction>
{
    public void Configure(EntityTypeBuilder<WalletTransaction> builder)
    {
        builder.ToTable("WalletTransactions", "Loyalty");
        builder.HasKey(transaction => transaction.Id);
        builder.Property(transaction => transaction.Id).ValueGeneratedNever();
        builder.Property(transaction => transaction.WalletId).IsRequired();
        builder.Property(transaction => transaction.UserId).IsRequired();
        builder.Property(transaction => transaction.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(transaction => transaction.Kind).HasConversion<int>().IsRequired();
        builder.Property(transaction => transaction.Reason).HasMaxLength(200).IsRequired();
        builder.Property(transaction => transaction.Reference).HasMaxLength(200).IsRequired();
        // Refunds persist the unmodified Payments key with the "refund:" namespace prefix.
        // Payments accepts up to 128 characters, so this private wallet operation needs 135.
        builder.Property(transaction => transaction.IdempotencyKey).HasMaxLength(135).IsRequired();
        builder.Property(transaction => transaction.CreatedAt).IsRequired();
        builder.Property(transaction => transaction.Currency).HasMaxLength(8);
        builder.Property(transaction => transaction.PaymentRefundCurrency).HasMaxLength(8);
        builder.Property(transaction => transaction.PaymentRefundAmount).HasPrecision(18, 2);
        // One row per key per wallet: a retried refund or credit cannot double the money (D-15).
        builder.HasIndex(transaction => new { transaction.WalletId, transaction.IdempotencyKey }).IsUnique();
        builder.HasIndex(transaction => transaction.PaymentRefundId).IsUnique()
            .HasFilter("[PaymentRefundId] IS NOT NULL");
        builder.HasIndex(transaction => new { transaction.UserId, transaction.CreatedAt });
    }
}
