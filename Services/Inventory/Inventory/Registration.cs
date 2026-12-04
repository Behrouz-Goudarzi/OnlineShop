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
using OnlineShop.Services.Inventory.Features.Purchasing.Queries;
using OnlineShop.Services.Inventory.Features.Stock.Queries;
using OnlineShop.Services.Inventory.Features.Stock;
using OnlineShop.Services.Inventory.Features.Stock.Commands;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Services.Inventory.Features.Transfers;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Database;
using Microsoft.Extensions.Configuration;

namespace OnlineShop.Services.Inventory;

public static class Registration
{
    public static IServiceCollection AddInventoryPersistence(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions)
    {
        services.AddDbContext<InventoryDbContext>(configureOptions);
        services.AddScoped<IInventoryDbContext>(provider => provider.GetRequiredService<InventoryDbContext>());
        services.AddScoped<IStockAvailabilityReader, StockAvailabilityReader>();
        services.AddScoped<IInventoryReservationService, InventoryReservationService>();
        services.AddScoped<IRestockService, RestockService>();
        services.AddScoped<ICancellationRestockService, CancellationRestockService>();
        return services;
    }

    /// <summary>
    /// Binds the <see cref="InventoryOptions"/> knobs and starts the outbox dispatcher that sends
    /// back-in-stock and low-stock notifications.
    /// </summary>
    public static IServiceCollection AddInventoryOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<InventoryOptions>(configuration.GetSection(InventoryOptions.SectionName));
        services.AddHostedService<InventoryOutboxDispatcher>();
        return services;
    }

    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Warehouse keepers record inbound stock; full back-office staff keep the same access.
        var admin = endpoints.MapGroup("").RequireAuthorization("Warehouse");
        CreateStockLocation.Map(admin); GetStockLocations.Map(admin); CreateSupplier.Map(admin); GetSuppliers.Map(admin);
        CreatePurchaseReceipt.Map(admin); AddPurchaseReceiptLine.Map(admin); ReceivePurchaseReceiptEndpoint.Map(admin);
        GetPurchaseReceipts.Map(admin); CancelPurchaseReceipt.Map(admin);
        GetStockBalances.Map(admin); GetStockLedger.Map(admin); GetStockAvailability.Map(admin); AdjustStock.Map(admin);
        admin.MapRecordStocktake();
        endpoints.MapStockTransferEndpoints();
        endpoints.MapBackInStockEndpoints();
        return endpoints;
    }
}
