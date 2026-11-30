using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Pos.Features.Shifts;
using OnlineShop.Services.Pos.Features.Terminals;
using OnlineShop.Services.Pos.Features.Sales;
using OnlineShop.Services.Pos.Features.Sales.Void;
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
        var backOffice = endpoints.MapGroup("/api/pos/terminals").RequireAuthorization("BackOffice");
        CreateTerminal.Map(backOffice);
        var cashier = endpoints.MapGroup("/api/pos").RequireAuthorization("Cashier");
        ListTerminals.Map(cashier);
        GetOpenCashierShift.Map(cashier);
        OpenCashierShift.Map(cashier);
        CloseCashierShift.Map(cashier);
        GetCashierShiftReport.Map(cashier);
        RecordPosSale.Map(cashier);
        QuotePosSale.Map(cashier);
        HoldPosBasket.Map(cashier);
        ListHeldPosBaskets.Map(cashier);
        ResumePosBasket.Map(cashier);
        var supervisor = endpoints.MapGroup("/api/pos").RequireAuthorization("Cashier").RequireAuthorization("Supervisor");
        VoidPosSale.Map(supervisor);
        return endpoints;
    }
}
