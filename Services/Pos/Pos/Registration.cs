using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Pos.Features.Shifts;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos;

public static class Registration
{
    public static IServiceCollection AddPosPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
    {
        services.AddDbContext<PosDbContext>(configure);
        return services;
    }

    public static IEndpointRouteBuilder MapPosEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var cashier = endpoints.MapGroup("/api/pos").RequireAuthorization("Cashier");
        OpenCashierShift.Map(cashier);
        CloseCashierShift.Map(cashier);
        return endpoints;
    }
}
