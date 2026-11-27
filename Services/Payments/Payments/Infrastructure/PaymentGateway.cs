using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace OnlineShop.Services.Payments.Infrastructure;

internal sealed record PaymentRedirect(string Token, string RedirectUrl);

internal interface IPaymentGateway
{
    string Name { get; }
    PaymentRedirect Start(decimal amount, string currency);
    bool IsSuccessfulCallback(string? status);
    bool VerifySignature(string token, string? signature);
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

    private string Sign(string token) =>
        Convert.ToHexString(HMACSHA256.HashData(_secret, Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
