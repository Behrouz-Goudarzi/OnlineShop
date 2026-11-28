using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Loyalty.Domain.AbandonedCarts;
using OnlineShop.Services.Loyalty.Domain.GiftCards;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub;
using OnlineShop.Services.Loyalty.Domain.Referrals;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Loyalty.Persistence;

public sealed class LoyaltyDbContext(DbContextOptions<LoyaltyDbContext> options)
    : EfDbContext(options), ILoyaltyDbContext
{
    internal DbSet<WalletAccount> Wallets => Set<WalletAccount>();
    internal DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    internal DbSet<GiftCard> GiftCards => Set<GiftCard>();
    internal DbSet<GiftCardRedemption> GiftCardRedemptions => Set<GiftCardRedemption>();
    internal DbSet<LoyaltyAccount> LoyaltyAccounts => Set<LoyaltyAccount>();
    internal DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();
    internal DbSet<ReferralCode> ReferralCodes => Set<ReferralCode>();
    internal DbSet<Referral> Referrals => Set<Referral>();
    internal DbSet<AbandonedCart> AbandonedCarts => Set<AbandonedCart>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LoyaltyDbContext).Assembly);
}
