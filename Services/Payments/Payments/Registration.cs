using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Payments.Features.Channels.Commands.CreatePaymentChannel;
using OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannels;
using OnlineShop.Services.Payments.Features.Channels.Queries.GetActivePaymentChannels;
using OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannelSnapshot;
using OnlineShop.Services.Payments.Features.Checkout.Commands.StartPayment;
using OnlineShop.Services.Payments.Features.Checkout.Commands.ConfirmPayment;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;
namespace OnlineShop.Services.Payments;
public static class Registration { public static IServiceCollection AddPaymentsPersistence(this IServiceCollection services,Action<DbContextOptionsBuilder> configureOptions){services.AddDbContext<PaymentsDbContext>(configureOptions);services.AddScoped<IPaymentsDbContext>(p=>p.GetRequiredService<PaymentsDbContext>());return services;} public static IServiceCollection AddPaymentsFeatures(this IServiceCollection services){services.AddValidatorsFromAssembly(typeof(Registration).Assembly,includeInternalTypes:true);services.AddSingleton<IPaymentGateway,SimulatedPaymentGateway>();services.AddScoped<IPaymentChannelSnapshotReader,PaymentChannelSnapshotReader>();return services;} public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder endpoints){var admin=endpoints.MapGroup("").RequireAuthorization("BackOffice");admin.MapCreatePaymentChannelEndpoint();admin.MapGetPaymentChannelsEndpoint();endpoints.MapGetActivePaymentChannelsEndpoint();endpoints.MapStartPaymentEndpoint();endpoints.MapConfirmPaymentEndpoint();return endpoints;} }
