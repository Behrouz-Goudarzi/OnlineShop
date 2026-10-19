using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Payments.Features.Channels.Commands.CreatePaymentChannel;
using OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannels;
namespace OnlineShop.Services.Payments;
public static class Registration { public static IServiceCollection AddPaymentsPersistence(this IServiceCollection services,Action<DbContextOptionsBuilder> configureOptions){services.AddDbContext<PaymentsDbContext>(configureOptions);services.AddScoped<IPaymentsDbContext>(p=>p.GetRequiredService<PaymentsDbContext>());return services;} public static IServiceCollection AddPaymentsFeatures(this IServiceCollection services){services.AddValidatorsFromAssembly(typeof(Registration).Assembly,includeInternalTypes:true);return services;} public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder endpoints){var admin=endpoints.MapGroup("").RequireAuthorization("BackOffice");admin.MapCreatePaymentChannelEndpoint();admin.MapGetPaymentChannelsEndpoint();return endpoints;} }
