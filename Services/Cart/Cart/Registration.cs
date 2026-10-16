using Microsoft.AspNetCore.Routing;using Microsoft.EntityFrameworkCore;using Microsoft.Extensions.DependencyInjection;using OnlineShop.Services.Cart.Features.Cart;
namespace OnlineShop.Services.Cart;
public static class Registration{public static IServiceCollection AddCartPersistence(this IServiceCollection s,Action<DbContextOptionsBuilder> c){s.AddDbContext<CartDbContext>(c);s.AddScoped<ICartDbContext>(p=>p.GetRequiredService<CartDbContext>());return s;}public static IEndpointRouteBuilder MapCartServiceEndpoints(this IEndpointRouteBuilder e)=>e.MapCartEndpoints();}
