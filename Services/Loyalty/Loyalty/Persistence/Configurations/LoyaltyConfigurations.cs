using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub;

namespace OnlineShop.Services.Loyalty.Persistence.Configurations;

internal sealed class LoyaltyAccountConfiguration : IEntityTypeConfiguration<LoyaltyAccount>
{
    public void Configure(EntityTypeBuilder<LoyaltyAccount> builder)
    {
        builder.ToTable("LoyaltyAccounts", "Loyalty");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.UserId).IsRequired();
        builder.HasIndex(account => account.UserId).IsUnique();
        builder.Property(account => account.Points).IsRequired();
        builder.Property(account => account.WindowSpend).HasPrecision(18, 2).IsRequired();
        builder.Property(account => account.Tier).HasConversion<int>().IsRequired();
        builder.Property(account => account.UpdatedAt).IsRequired();
    }
}

internal sealed class LoyaltyTransactionConfiguration : IEntityTypeConfiguration<LoyaltyTransaction>
{
    public void Configure(EntityTypeBuilder<LoyaltyTransaction> builder)
    {
        builder.ToTable("LoyaltyTransactions", "Loyalty");
        builder.HasKey(transaction => transaction.Id);
        builder.Property(transaction => transaction.Id).ValueGeneratedNever();
        builder.Property(transaction => transaction.AccountId).IsRequired();
        builder.Property(transaction => transaction.UserId).IsRequired();
        builder.Property(transaction => transaction.Points).IsRequired();
        builder.Property(transaction => transaction.Kind).HasConversion<int>().IsRequired();
        builder.Property(transaction => transaction.Reference).HasMaxLength(200).IsRequired();
        builder.Property(transaction => transaction.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(transaction => transaction.CreatedAt).IsRequired();
        builder.HasIndex(transaction => transaction.IdempotencyKey).IsUnique();
        builder.HasIndex(transaction => new { transaction.UserId, transaction.CreatedAt });
    }
}
