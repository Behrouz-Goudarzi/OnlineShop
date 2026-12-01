using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineShop.Services.Payments.Infrastructure;

namespace OnlineShop.Integration.Tests.Infrastructure;

internal sealed class UnavailablePaymentGatewayFactory : TestApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPaymentGateway>();
            services.AddSingleton<IPaymentGateway, UnavailablePaymentGateway>();
        });
    }
}

internal sealed class UnavailablePaymentGateway : IPaymentGateway
{
    public string Name => "Unavailable test gateway";
    public PaymentRedirect Start(decimal amount, string currency) =>
        throw new PaymentGatewayUnavailableException("Simulated provider outage.");
    public bool IsSuccessfulCallback(string? status) => false;
    public bool VerifySignature(string token, string? signature) => false;
    public Task<GatewayVerification> VerifyAsync(string token, decimal amount, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GatewayVerification(false, null, "Unavailable"));
    public Task<GatewayRefund> RefundAsync(string token, decimal amount, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GatewayRefund(false, null, "Unavailable"));
}
