using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Promotions.Features.Coupons;
using OnlineShop.Services.Promotions.Features.Coupons.Commands.ChangeCouponStatus;
using OnlineShop.Services.Promotions.Features.Coupons.Commands.CreateCoupon;
using OnlineShop.Services.Promotions.Features.Coupons.Commands.UpdateCoupon;
using OnlineShop.Services.Promotions.Features.Coupons.Queries.GetCouponPerformance;
using OnlineShop.Services.Promotions.Features.Coupons.Queries.ListCoupons;
using OnlineShop.Services.Promotions.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Promotions;

public static class Registration
{
    public static IServiceCollection AddPromotionsPersistence(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configure)
    {
        services.AddDbContext<PromotionsDbContext>(configure);
        services.AddScoped<IPromotionsDbContext>(provider => provider.GetRequiredService<PromotionsDbContext>());
        services.AddScoped<ICouponService, CouponRedemptionService>();
        return services;
    }

    public static IEndpointRouteBuilder MapPromotionsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapListCouponsEndpoint();
        endpoints.MapCreateCouponEndpoint();
        endpoints.MapUpdateCouponEndpoint();
        endpoints.MapChangeCouponStatusEndpoint();
        endpoints.MapGetCouponPerformanceEndpoint();
        return endpoints;
    }
}
