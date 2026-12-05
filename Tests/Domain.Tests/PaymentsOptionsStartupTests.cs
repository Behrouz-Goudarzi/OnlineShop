using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Payments;
using OnlineShop.Services.Payments.Features.Verification;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class PaymentsOptionsStartupTests
{
    [Fact]
    public async Task Default_payment_options_pass_startup_validation()
    {
        using var host = CreateHost(new Dictionary<string, string?>());

        await host.StartAsync();

        var options = host.Services.GetRequiredService<IOptions<PaymentsOptions>>().Value;
        Assert.Equal(15, options.VerifyAfterMinutes);
        Assert.Equal(120, options.AbandonAfterMinutes);
        await host.StopAsync();
    }

    [Fact]
    public async Task Invalid_abandon_window_fails_during_host_startup()
    {
        using var host = CreateHost(new Dictionary<string, string?>
        {
            ["Payments:VerifyAfterMinutes"] = "15",
            ["Payments:AbandonAfterMinutes"] = "10"
        });

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains(exception.Failures,
            failure => failure.Contains("Payments:AbandonAfterMinutes must be greater than Payments:VerifyAfterMinutes.",
                StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(1, 2, true, null)]
    [InlineData(1, 1, false, "Payments:AbandonAfterMinutes must be greater than Payments:VerifyAfterMinutes.")]
    [InlineData(0, 2, false, "Payments:VerifyAfterMinutes must be at least 1.")]
    [InlineData(1, 0, false, "Payments:AbandonAfterMinutes must be at least 1.")]
    public async Task Configured_boundary_values_are_validated_at_startup(int verifyAfterMinutes,
        int abandonAfterMinutes, bool valid, string? expectedFailure)
    {
        using var host = CreateHost(new Dictionary<string, string?>
        {
            ["Payments:VerifyAfterMinutes"] = verifyAfterMinutes.ToString(),
            ["Payments:AbandonAfterMinutes"] = abandonAfterMinutes.ToString()
        });

        if (valid)
        {
            await host.StartAsync();
            await host.StopAsync();
            return;
        }

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Contains(exception.Failures, failure => failure.Contains(expectedFailure!, StringComparison.Ordinal));
    }

    private static IHost CreateHost(IDictionary<string, string?> settings)
    {
        var builder = new HostBuilder()
            .ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings))
            .ConfigureServices((context, services) =>
            {
                services.AddPaymentsFeatures(context.Configuration);
                var verificationWorker = services.Single(descriptor => descriptor.ServiceType == typeof(IHostedService)
                    && descriptor.ImplementationType == typeof(PaymentVerificationWorker));
                services.Remove(verificationWorker);
            });

        return builder.Build();
    }
}
