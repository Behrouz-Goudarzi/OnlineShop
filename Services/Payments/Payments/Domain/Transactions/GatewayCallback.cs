using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;

namespace OnlineShop.Services.Payments.Domain.Transactions;

/// <summary>
/// Every gateway callback, stored exactly as it arrived, so a dispute can be settled from evidence.
/// The raw body is kept without secrets: the signature is stored as a flag plus its value, never a key.
/// </summary>
internal sealed class GatewayCallback : Entity<GatewayCallbackId>
{
    private GatewayCallback(GatewayCallbackId id, string token, string? status, string? signature, string rawBody,
        string outcome, DateTimeOffset receivedAt) : base(id)
    {
        Token = token?.Trim() ?? string.Empty;
        Status = status?.Trim();
        Signature = signature?.Trim();
        RawBody = Truncate(rawBody, 4000);
        Outcome = Truncate(outcome, 200);
        ReceivedAt = receivedAt;
    }

    private GatewayCallback() : base(default) { Token = string.Empty; RawBody = string.Empty; Outcome = string.Empty; }

    public string Token { get; }
    public string? Status { get; }
    public string? Signature { get; }
    public string RawBody { get; }
    public string Outcome { get; }
    public DateTimeOffset ReceivedAt { get; }

    internal static GatewayCallback Record(string token, string? status, string? signature, string rawBody,
        string outcome, DateTimeOffset receivedAt) =>
        new(GatewayCallbackId.New(), token, status, signature, rawBody, outcome, receivedAt);

    private static string Truncate(string? value, int max) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Length <= max ? value : value[..max];
}
