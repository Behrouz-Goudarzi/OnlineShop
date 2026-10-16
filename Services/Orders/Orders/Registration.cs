using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
using OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
using OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
namespace OnlineShop.Services.Orders;
public static class Registration
{
    public static IServiceCollection AddOrdersPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configureOptions) { services.AddDbContext<OrdersDbContext>(configureOptions); services.AddScoped<IOrdersDbContext>(p => p.GetRequiredService<OrdersDbContext>()); return services; }
    public static IServiceCollection AddOrdersFeatures(this IServiceCollection services) { services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true); return services; }
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder endpoints) { endpoints.MapCreateOrderEndpoint(); endpoints.MapChangeOrderStatusEndpoint(); endpoints.MapGetOrdersEndpoint(); return endpoints; }
}
