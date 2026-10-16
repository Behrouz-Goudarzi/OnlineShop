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
        CreateStockLocation.Map(endpoints); GetStockLocations.Map(endpoints); CreateSupplier.Map(endpoints); GetSuppliers.Map(endpoints);
        CreatePurchaseReceipt.Map(endpoints); AddPurchaseReceiptLine.Map(endpoints); ReceivePurchaseReceiptEndpoint.Map(endpoints);
        GetStockBalances.Map(endpoints); GetStockLedger.Map(endpoints); return endpoints;
    }
}
