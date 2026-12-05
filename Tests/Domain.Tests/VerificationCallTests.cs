using OnlineShop.Services.Payments.Features.Verification;
using OnlineShop.Services.Payments.Infrastructure;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class VerificationCallTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Normal_verify_response_is_returned_unchanged(bool paid)
    {
        var response = new GatewayVerification(paid, "provider-reference", paid ? null : "declined");
        var gateway = new FakePaymentGateway((_, _, _) => Task.FromResult(response));

        var result = await PaymentVerificationWorker.CallVerifyAsync(gateway, "payment-token", 125m,
            CancellationToken.None);

        Assert.False(result.IsTransientFailure);
        Assert.Same(response, result.Response);
        Assert.Equal("provider-reference", result.Response!.Reference);
    }

    [Fact]
    public async Task Gateway_unavailable_is_a_transient_failure()
    {
        var gateway = new FakePaymentGateway((_, _, _) =>
            Task.FromException<GatewayVerification>(new PaymentGatewayUnavailableException("unavailable")));

        var result = await PaymentVerificationWorker.CallVerifyAsync(gateway, "payment-token", 125m,
            CancellationToken.None);

        Assert.True(result.IsTransientFailure);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task Verify_timeout_is_a_transient_failure()
    {
        var gateway = new FakePaymentGateway((_, _, _) =>
            Task.FromException<GatewayVerification>(new TimeoutException("timeout")));

        var result = await PaymentVerificationWorker.CallVerifyAsync(gateway, "payment-token", 125m,
            CancellationToken.None);

        Assert.True(result.IsTransientFailure);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task Cancellation_is_propagated()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var gateway = new FakePaymentGateway((_, _, token) =>
            Task.FromCanceled<GatewayVerification>(token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            PaymentVerificationWorker.CallVerifyAsync(gateway, "payment-token", 125m, cancellation.Token));
    }

    [Fact]
    public async Task Unexpected_gateway_exception_is_propagated()
    {
        var failure = new InvalidOperationException("unexpected");
        var gateway = new FakePaymentGateway((_, _, _) => Task.FromException<GatewayVerification>(failure));

        var propagated = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            PaymentVerificationWorker.CallVerifyAsync(gateway, "payment-token", 125m, CancellationToken.None));

        Assert.Same(failure, propagated);
    }

    private sealed class FakePaymentGateway(
        Func<string, decimal, CancellationToken, Task<GatewayVerification>> verify) : IPaymentGateway
    {
        public string Name => "Fake";
        public PaymentRedirect Start(decimal amount, string currency) => throw new NotSupportedException();
        public bool IsSuccessfulCallback(string? status) => throw new NotSupportedException();
        public bool VerifySignature(string token, string? signature) => throw new NotSupportedException();
        public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) => verify(token, amount, cancellationToken);
        public Task<GatewayRefund> RefundAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
