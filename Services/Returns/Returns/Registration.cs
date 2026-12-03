using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Returns.Features.ReturnRequests.Commands.CreateReturn;
using OnlineShop.Services.Returns.Features.ReturnRequests.Commands.DecideReturn;
using OnlineShop.Services.Returns.Features.ReturnRequests.Commands.RefundReturn;
using OnlineShop.Services.Returns.Features.ReturnRequests.Queries.GetReturns;
using OnlineShop.Services.Returns.Persistence;

namespace OnlineShop.Services.Returns;

public static class Registration
{
    public static IServiceCollection AddReturnsPersistence(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configure)
    {
        services.AddDbContext<ReturnsDbContext>(configure);
        services.AddScoped<IReturnsDbContext>(provider => provider.GetRequiredService<ReturnsDbContext>());
        return services;
    }

    public static IEndpointRouteBuilder MapReturnsEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapCreateReturnEndpoint()
            .MapGetReturnsEndpoints()
            .MapDecideReturnEndpoints()
            .MapRequestReturnRefundEndpoint()
            .MapRefundReturnEndpoint();
}
