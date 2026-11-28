namespace OnlineShop.Services.Accounting;

/// <summary>
/// Posting rules the owner can change without a deployment (§7, D-27). Accounts are resolved by
/// code, so renaming an account in the chart does not break the posting.
/// </summary>
public sealed class AccountingOptions
{
    public const string SectionName = "Accounting";

    /// <summary>Debited with the invoice total: what the customer owes or what the gateway holds.</summary>
    public string ReceivableAccountCode { get; set; } = "1100";

    /// <summary>Credited with the goods value (subtotal − discount + shipping).</summary>
    public string SalesAccountCode { get; set; } = "4100";

    /// <summary>Credited with the tax part of the sale (D-04).</summary>
    public string TaxPayableAccountCode { get; set; } = "2200";

    /// <summary>Debited when money is refunded to the customer.</summary>
    public string RefundAccountCode { get; set; } = "1100";

    /// <summary>How many invoice PDFs are rendered per minute, so a download storm cannot exhaust the CPU.</summary>
    public int PdfPerMinute { get; set; } = 60;
}
