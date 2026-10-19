using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Inventory.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Inventory.Features.Locations.Commands;
using OnlineShop.Services.Inventory.Features.Locations.Queries;
using OnlineShop.Services.Inventory.Features.Suppliers.Commands;
using OnlineShop.Services.Inventory.Features.Suppliers.Queries;
using OnlineShop.Services.Inventory.Features.Purchasing.Commands;
using OnlineShop.Services.Inventory.Features.Purchasing.Commands.ReceivePurchaseReceipt;
using OnlineShop.Services.Inventory.Features.Stock.Queries;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory;

public static class Registration
{
    public static IServiceCollection AddInventoryPersistence(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions)
    {
        services.AddDbContext<InventoryDbContext>(configureOptions);
        services.AddScoped<IInventoryDbContext>(provider => provider.GetRequiredService<InventoryDbContext>());
        return services;
    }

    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("").RequireAuthorization("BackOffice");
        CreateStockLocation.Map(admin); GetStockLocations.Map(admin); CreateSupplier.Map(admin); GetSuppliers.Map(admin);
        CreatePurchaseReceipt.Map(admin); AddPurchaseReceiptLine.Map(admin); ReceivePurchaseReceiptEndpoint.Map(admin);
        GetStockBalances.Map(admin); GetStockLedger.Map(admin); return endpoints;
    }
}
