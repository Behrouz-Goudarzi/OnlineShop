using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Payments.Features.Channels.Commands.CreatePaymentChannel;
using OnlineShop.Services.Payments.Features.Channels;
using OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannels;
using OnlineShop.Services.Payments.Features.Channels.Queries.GetActivePaymentChannels;
using OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannelSnapshot;
using OnlineShop.Services.Payments.Features.Checkout.Commands.StartPayment;
using OnlineShop.Services.Payments.Features.Checkout.Commands.ConfirmPayment;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Features.Verification;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;
namespace OnlineShop.Services.Payments;
public static class Registration
{
    public static IServiceCollection AddPaymentsPersistence(this IServiceCollection services,Action<DbContextOptionsBuilder> configureOptions){services.AddDbContext<PaymentsDbContext>(configureOptions);services.AddScoped<IPaymentsDbContext>(p=>p.GetRequiredService<PaymentsDbContext>());return services;}
    public static IServiceCollection AddPaymentsFeatures(this IServiceCollection services,IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly,includeInternalTypes:true);
        services.AddSingleton<IPaymentGateway,SimulatedPaymentGateway>();
        services.AddScoped<IPaymentChannelSnapshotReader,PaymentChannelSnapshotReader>();
        services.AddScoped<ICashOnDeliveryPolicy,CashOnDeliveryPolicy>();
        services.AddScoped<RefundCompletionService>();
        services.AddScoped<RefundWalletEvidenceEvaluator>();
        services.AddScoped<IRefundResultWriter, RefundResultWriter>();
        services.AddScoped<RefundService>();
        services.AddScoped<ReturnRefundsService>();
        services.AddScoped<IReturnRefundRequester>(provider => provider.GetRequiredService<ReturnRefundsService>());
        services.AddScoped<IReturnRefundEvidenceReader>(provider => provider.GetRequiredService<ReturnRefundsService>());
        services.AddScoped<IPendingPaymentReader,PendingPaymentReader>();
        services.AddSingleton<IValidateOptions<PaymentsOptions>, PaymentsOptionsValidator>();
        services.AddOptions<PaymentsOptions>()
            .Bind(configuration.GetSection(PaymentsOptions.SectionName))
            .ValidateOnStart();
        services.AddHostedService<PaymentVerificationWorker>();
        return services;
    }
    public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder endpoints){var admin=endpoints.MapGroup("").RequireAuthorization("BackOffice");admin.MapCreatePaymentChannelEndpoint();admin.MapGetPaymentChannelsEndpoint();endpoints.MapGetActivePaymentChannelsEndpoint();endpoints.MapStartPaymentEndpoint();endpoints.MapConfirmPaymentEndpoint();endpoints.MapRefundEndpoints();endpoints.MapPaymentAdminEndpoints();return endpoints;}
}
