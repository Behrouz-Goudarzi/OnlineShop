using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace OnlineShop.Services.Payments.Infrastructure;

internal sealed record PaymentRedirect(string Token, string RedirectUrl);

/// <summary>What the provider says about a payment nobody sent a callback for.</summary>
internal sealed record GatewayVerification(bool Paid, string? Reference, string? Error);

/// <summary>The provider's refund result; unknown is never treated as a decline.</summary>
internal enum GatewayRefundStatus
{
    Succeeded,
    Declined,
    Unknown
}

internal sealed record GatewayRefund(GatewayRefundStatus Status, string? Reference, string? Error)
{
    public static GatewayRefund Success(string? reference) => new(GatewayRefundStatus.Succeeded, reference, null);
    public static GatewayRefund Declined(string? error) => new(GatewayRefundStatus.Declined, null, error);
    public static GatewayRefund Unknown(string? error) => new(GatewayRefundStatus.Unknown, null, error);
}

/// <summary>A provider could not start a payment because its service is temporarily unavailable.</summary>
internal sealed class PaymentGatewayUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>
/// A provider may throw this only when it has documented, conclusive evidence that no start was
/// accepted. Timeouts and transport failures must not use this exception.
/// </summary>
internal sealed class PaymentGatewayStartRejectedException(string message, Exception? innerException = null)
    : Exception(message, innerException);

internal interface IPaymentGateway
{
    string Name { get; }
    PaymentRedirect Start(decimal amount, string currency);
    bool IsSuccessfulCallback(string? status);
    bool VerifySignature(string token, string? signature);
    Task<GatewayVerification> VerifyAsync(string token, decimal amount, CancellationToken cancellationToken = default);
    Task<GatewayRefund> RefundAsync(string token, decimal amount, CancellationToken cancellationToken = default);
}

/// <summary>
/// Stand-in for a real PSP (Zarinpal, Zibal, IDPay, ...). It mints a token, sends the buyer back to
/// the storefront with a signed status, and refuses any callback whose signature it did not issue.
/// Swapping in a real provider means implementing this interface and calling the provider's verify
/// endpoint inside <see cref="IsSuccessfulCallback"/>; nothing else in the flow changes.
/// </summary>
internal sealed class SimulatedPaymentGateway : IPaymentGateway
{
    private readonly byte[] _secret;
    private readonly string _returnUrl;

    public SimulatedPaymentGateway(IConfiguration configuration)
    {
        var configured = configuration["Payments:Gateway:Secret"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            // Derive a stable, domain-separated key so callbacks survive a restart and the
            // simulated gateway never falls back to a per-process random secret.
            var signingKey = configuration["Authentication:SigningKey"];
            if (string.IsNullOrWhiteSpace(signingKey))
                throw new InvalidOperationException("Payments:Gateway:Secret or Authentication:SigningKey must be configured.");
            configured = Convert.ToBase64String(
                HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey), Encoding.UTF8.GetBytes("OnlineShop.Payments.Gateway")));
        }
        if (configured.Length < 32)
            throw new InvalidOperationException("Payments:Gateway:Secret must be at least 32 characters.");
        _secret = Encoding.UTF8.GetBytes(configured);
        _returnUrl = configuration["Payments:Gateway:ReturnUrl"] is { Length: > 0 } url
            ? url
            : "http://localhost:5173/payment/callback";
    }

    public string Name => "Simulated";

    public PaymentRedirect Start(decimal amount, string currency)
    {
        var token = Guid.NewGuid().ToString("N");
        var separator = _returnUrl.Contains('?') ? '&' : '?';
        var url = $"{_returnUrl}{separator}token={token}&status=success&sig={Sign(token)}";
        return new PaymentRedirect(token, url);
    }

    public bool IsSuccessfulCallback(string? status) =>
        string.Equals(status, "success", StringComparison.OrdinalIgnoreCase)
        || string.Equals(status, "ok", StringComparison.OrdinalIgnoreCase);

    public bool VerifySignature(string token, string? signature)
    {
        if (string.IsNullOrWhiteSpace(signature)) return false;
        var expected = Sign(token);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature.Trim()));
    }

    /// <summary>
    /// The simulation models a buyer who always completes: <see cref="Start"/> hands back a success
    /// URL, so a token that was minted here is a paid token. A real adapter calls the provider's
    /// verify endpoint here and returns what it says.
    /// </summary>
    public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(string.IsNullOrWhiteSpace(token)
            ? new GatewayVerification(false, null, "A token is required.")
            : new GatewayVerification(true, $"sim:{token}", null));

    public Task<GatewayRefund> RefundAsync(string token, decimal amount,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(string.IsNullOrWhiteSpace(token)
            ? GatewayRefund.Declined("A token is required.")
            : GatewayRefund.Success($"refund:{token}"));

    private string Sign(string token) =>
        Convert.ToHexString(HMACSHA256.HashData(_secret, Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
