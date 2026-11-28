namespace OnlineShop.Services.Loyalty.Domain.Wallets.Enumerations;

/// <summary>Why money moved. The kind is stored so the ledger can be read without the code that wrote it.</summary>
public enum WalletTransactionKind
{
    /// <summary>A gateway refund or an overpayment handed back (D-25b).</summary>
    Refund = 1,
    /// <summary>A refund the gateway refused, moved to the wallet (D-06).</summary>
    RefundFallback = 2,
    /// <summary>Cash put in by the shop, for example a goodwill credit.</summary>
    ManualCredit = 3,
    /// <summary>Cash taken out by the shop, for example a correction.</summary>
    ManualDebit = 4,
    /// <summary>Spent at checkout on an order.</summary>
    OrderPayment = 5,
    /// <summary>Given back because the order was cancelled before it was paid.</summary>
    OrderReversal = 6
}
