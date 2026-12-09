using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Integration.Tests.Mocks;

/// <summary>Configurable test doubles for the financial service contracts consumed across modules.</summary>
internal sealed class FinancialServiceMocks
{
    public PaymentRefundWalletMock PaymentRefundWallet { get; } = new();
    public WalletServiceMock Wallet { get; } = new();
    public LoyaltyServiceMock Loyalty { get; } = new();
    public ReturnRefundMocks Returns { get; } = new();

    public void Replace(IServiceCollection services)
    {
        services.RemoveAll<IPaymentRefundWallet>();
        services.AddSingleton<IPaymentRefundWallet>(PaymentRefundWallet);
        services.RemoveAll<IPaymentRefundCreditEvidenceReader>();
        services.AddSingleton<IPaymentRefundCreditEvidenceReader>(PaymentRefundWallet);
        services.RemoveAll<IWalletService>();
        services.AddSingleton<IWalletService>(Wallet);
        services.RemoveAll<ILoyaltyService>();
        services.AddSingleton<ILoyaltyService>(Loyalty);
        services.RemoveAll<IReturnRefundRequester>();
        services.AddSingleton<IReturnRefundRequester>(Returns);
        services.RemoveAll<IReturnRefundEvidenceReader>();
        services.AddSingleton<IReturnRefundEvidenceReader>(Returns);
    }
}

internal sealed class PaymentRefundWalletMock : IPaymentRefundWallet
{
    private int _creditCalls;
    private int _findCalls;

    public int CreditCalls => Volatile.Read(ref _creditCalls);
    public int FindCalls => Volatile.Read(ref _findCalls);
    public Func<Guid, Guid, decimal, string, string, string, string, CancellationToken, Task<WalletMovement>>? CreditHandler { get; set; }
    public Func<Guid, CancellationToken, Task<PaymentRefundCreditEvidence?>>? FindHandler { get; set; }

    public Task<WalletMovement> CreditAsync(Guid paymentRefundId, Guid userId, decimal refundAmount,
        string refundCurrency, string reason, string reference, string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _creditCalls);
        return CreditHandler?.Invoke(paymentRefundId, userId, refundAmount, refundCurrency, reason, reference,
                   idempotencyKey, cancellationToken)
               ?? Task.FromException<WalletMovement>(NotConfigured(nameof(CreditAsync)));
    }

    public Task<PaymentRefundCreditEvidence?> FindAsync(Guid paymentRefundId,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _findCalls);
        return FindHandler?.Invoke(paymentRefundId, cancellationToken)
               ?? Task.FromException<PaymentRefundCreditEvidence?>(NotConfigured(nameof(FindAsync)));
    }

    private static InvalidOperationException NotConfigured(string method) =>
        new($"Configure a {method} handler before invoking the financial service mock.");
}

internal sealed class WalletServiceMock : IWalletService
{
    private int _creditCalls;
    private int _refundCreditCalls;
    private int _debitCalls;
    private int _balanceCalls;

    public int CreditCalls => Volatile.Read(ref _creditCalls);
    public int RefundCreditCalls => Volatile.Read(ref _refundCreditCalls);
    public int DebitCalls => Volatile.Read(ref _debitCalls);
    public int BalanceCalls => Volatile.Read(ref _balanceCalls);
    public Func<Guid, decimal, string, string, string, CancellationToken, Task<WalletMovement>>? CreditHandler { get; set; }
    public Func<Guid, decimal, string, string, string, string, CancellationToken, Task<WalletMovement>>? RefundCreditHandler { get; set; }
    public Func<Guid, decimal, string, string, string, CancellationToken, Task<WalletMovement>>? DebitHandler { get; set; }
    public Func<Guid, CancellationToken, Task<decimal>>? BalanceHandler { get; set; }

    public Task<WalletMovement> CreditAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _creditCalls);
        return CreditHandler?.Invoke(userId, amount, reason, reference, idempotencyKey, cancellationToken)
               ?? Task.FromException<WalletMovement>(NotConfigured(nameof(CreditAsync)));
    }

    public Task<WalletMovement> CreditRefundAsync(Guid userId, decimal amount, string currency, string reason,
        string reference, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _refundCreditCalls);
        return RefundCreditHandler?.Invoke(userId, amount, currency, reason, reference, idempotencyKey, cancellationToken)
               ?? Task.FromException<WalletMovement>(NotConfigured(nameof(CreditRefundAsync)));
    }

    public Task<WalletMovement> DebitAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _debitCalls);
        return DebitHandler?.Invoke(userId, amount, reason, reference, idempotencyKey, cancellationToken)
               ?? Task.FromException<WalletMovement>(NotConfigured(nameof(DebitAsync)));
    }

    public Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _balanceCalls);
        return BalanceHandler?.Invoke(userId, cancellationToken)
               ?? Task.FromException<decimal>(NotConfigured(nameof(GetBalanceAsync)));
    }

    private static InvalidOperationException NotConfigured(string method) =>
        new($"Configure a {method} handler before invoking the financial service mock.");
}

internal sealed class LoyaltyServiceMock : ILoyaltyService
{
    private int _earnCalls;
    private int _clawbackCalls;
    private int _referralCalls;

    public int EarnCalls => Volatile.Read(ref _earnCalls);
    public int ClawbackCalls => Volatile.Read(ref _clawbackCalls);
    public int ReferralCalls => Volatile.Read(ref _referralCalls);
    public Func<Guid, Guid, decimal, CancellationToken, Task<LoyaltyAward>>? EarnHandler { get; set; }
    public Func<Guid, Guid, decimal, CancellationToken, Task<int>>? ClawbackHandler { get; set; }
    public Func<Guid, Guid, CancellationToken, Task>? ReferralHandler { get; set; }

    public Task<LoyaltyAward> EarnOnOrderAsync(Guid userId, Guid orderId, decimal paidAmount,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _earnCalls);
        return EarnHandler?.Invoke(userId, orderId, paidAmount, cancellationToken)
               ?? Task.FromException<LoyaltyAward>(NotConfigured(nameof(EarnOnOrderAsync)));
    }

    public Task<int> ClawbackOnReturnAsync(Guid userId, Guid returnId, decimal refundedAmount,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _clawbackCalls);
        return ClawbackHandler?.Invoke(userId, returnId, refundedAmount, cancellationToken)
               ?? Task.FromException<int>(NotConfigured(nameof(ClawbackOnReturnAsync)));
    }

    public Task RewardReferralAsync(Guid inviteeUserId, Guid orderId, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _referralCalls);
        return ReferralHandler?.Invoke(inviteeUserId, orderId, cancellationToken)
               ?? Task.FromException(NotConfigured(nameof(RewardReferralAsync)));
    }

    private static InvalidOperationException NotConfigured(string method) =>
        new($"Configure a {method} handler before invoking the financial service mock.");
}

internal sealed class ReturnRefundMocks : IReturnRefundRequester, IReturnRefundEvidenceReader
{
    private int _requestCalls;
    private int _findCalls;

    public int RequestCalls => Volatile.Read(ref _requestCalls);
    public int FindCalls => Volatile.Read(ref _findCalls);
    public Func<ReturnRefundRequest, CancellationToken, Task<ReturnRefundRequestResult>>? RequestHandler { get; set; }
    public Func<Guid, CancellationToken, Task<ReturnRefundEvidence?>>? FindHandler { get; set; }

    public Task<ReturnRefundRequestResult> RequestAsync(ReturnRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _requestCalls);
        return RequestHandler?.Invoke(request, cancellationToken)
               ?? Task.FromException<ReturnRefundRequestResult>(NotConfigured(nameof(RequestAsync)));
    }

    public Task<ReturnRefundEvidence?> FindAsync(Guid returnRequestId, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _findCalls);
        return FindHandler?.Invoke(returnRequestId, cancellationToken)
               ?? Task.FromException<ReturnRefundEvidence?>(NotConfigured(nameof(FindAsync)));
    }

    private static InvalidOperationException NotConfigured(string method) =>
        new($"Configure a {method} handler before invoking the financial service mock.");
}
