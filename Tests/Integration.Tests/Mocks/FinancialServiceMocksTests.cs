using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Mocks;
using OnlineShop.Shared.Contracts;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class FinancialServiceMocksTests
{
    [Fact]
    public async Task FinancialServiceMocks_replace_service_registrations_and_record_calls()
    {
        var services = new ServiceCollection();
        services.AddScoped<IPaymentRefundWallet>(_ => throw new InvalidOperationException("Original registration resolved."));
        services.AddScoped<IPaymentRefundCreditEvidenceReader>(_ => throw new InvalidOperationException("Original registration resolved."));
        services.AddScoped<IWalletService>(_ => throw new InvalidOperationException("Original registration resolved."));
        services.AddScoped<ILoyaltyService>(_ => throw new InvalidOperationException("Original registration resolved."));
        services.AddScoped<IReturnRefundRequester>(_ => throw new InvalidOperationException("Original registration resolved."));
        services.AddScoped<IReturnRefundEvidenceReader>(_ => throw new InvalidOperationException("Original registration resolved."));

        var mocks = new FinancialServiceMocks();
        mocks.Replace(services);

        Assert.Equal(1, services.Count(descriptor => descriptor.ServiceType == typeof(IPaymentRefundWallet)));
        Assert.Equal(1, services.Count(descriptor => descriptor.ServiceType == typeof(IPaymentRefundCreditEvidenceReader)));
        Assert.Equal(1, services.Count(descriptor => descriptor.ServiceType == typeof(IWalletService)));
        Assert.Equal(1, services.Count(descriptor => descriptor.ServiceType == typeof(ILoyaltyService)));
        Assert.Equal(1, services.Count(descriptor => descriptor.ServiceType == typeof(IReturnRefundRequester)));
        Assert.Equal(1, services.Count(descriptor => descriptor.ServiceType == typeof(IReturnRefundEvidenceReader)));

        using var provider = services.BuildServiceProvider();
        Assert.Same(mocks.PaymentRefundWallet, provider.GetRequiredService<IPaymentRefundWallet>());
        Assert.Same(mocks.PaymentRefundWallet, provider.GetRequiredService<IPaymentRefundCreditEvidenceReader>());
        Assert.Same(mocks.Wallet, provider.GetRequiredService<IWalletService>());
        Assert.Same(mocks.Loyalty, provider.GetRequiredService<ILoyaltyService>());
        Assert.Same(mocks.Returns, provider.GetRequiredService<IReturnRefundRequester>());
        Assert.Same(mocks.Returns, provider.GetRequiredService<IReturnRefundEvidenceReader>());

        mocks.PaymentRefundWallet.CreditHandler = (_, _, _, _, _, _, _, _) =>
            Task.FromResult(WalletMovement.Ok(42m));
        var movement = await provider.GetRequiredService<IPaymentRefundWallet>()
            .CreditAsync(Guid.NewGuid(), Guid.NewGuid(), 42m, "IRR", "test", "test", "financial-mock-smoke");

        Assert.True(movement.Succeeded);
        Assert.Equal(42m, movement.Balance);
        Assert.Equal(1, mocks.PaymentRefundWallet.CreditCalls);
    }
}
