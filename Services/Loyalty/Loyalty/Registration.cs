using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Loyalty.Features.AbandonedCarts;
using OnlineShop.Services.Loyalty.Features.GiftCards;
using OnlineShop.Services.Loyalty.Features.LoyaltyClub;
using OnlineShop.Services.Loyalty.Features.Referrals;
using OnlineShop.Services.Loyalty.Features.Wallets;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Loyalty;

public static class Registration
{
    public static IServiceCollection AddLoyaltyPersistence(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configure)
    {
        services.AddDbContext<LoyaltyDbContext>(configure);
        services.AddScoped<ILoyaltyDbContext>(provider => provider.GetRequiredService<LoyaltyDbContext>());
        return services;
    }

    public static IServiceCollection AddLoyaltyFeatures(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LoyaltyOptions>(configuration.GetSection(LoyaltyOptions.SectionName));
        services.AddScoped<WalletService>();
        services.AddScoped<IWalletService>(provider => provider.GetRequiredService<WalletService>());
        services.AddScoped<IPaymentRefundWallet>(provider => provider.GetRequiredService<WalletService>());
        services.AddScoped<IPaymentRefundCreditEvidenceReader>(provider => provider.GetRequiredService<WalletService>());
        services.AddScoped<GiftCardService>();
        services.AddScoped<IGiftCardReader>(provider => provider.GetRequiredService<GiftCardService>());
        services.AddScoped<LoyaltyService>();
        services.AddScoped<ILoyaltyService>(provider => provider.GetRequiredService<LoyaltyService>());
        services.AddHostedService<AbandonedCartWorker>();
        return services;
    }

    public static IEndpointRouteBuilder MapLoyaltyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapWalletEndpoints();
        endpoints.MapGiftCardEndpoints();
        endpoints.MapLoyaltyClubEndpoints();
        endpoints.MapReferralEndpoints();
        endpoints.MapAbandonedCartEndpoints();
        return endpoints;
    }
}
