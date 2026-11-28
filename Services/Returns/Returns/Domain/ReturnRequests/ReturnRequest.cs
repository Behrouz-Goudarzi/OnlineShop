using OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;
using OnlineShop.Services.Returns.Domain.ReturnRequests.StronglyTypeds;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Returns.Domain.ReturnRequests;

/// <summary>
/// A customer return (RMA). The aggregate owns the D-06 window and eligibility rules, the D-07
/// proportional refund amount, and the state machine. Restocking and the money movement happen
/// outside the aggregate, through the inventory and payment modules.
/// </summary>
public sealed class ReturnRequest : AggregateRoot<ReturnRequestId>
{
    /// <summary>D-06: a return must be requested within seven days of delivery.</summary>
    public static readonly TimeSpan ReturnWindow = TimeSpan.FromDays(7);

    /// <summary>D-06: a defective, wrong or damaged item must be reported within 24 hours.</summary>
    public static readonly TimeSpan DamageReportWindow = TimeSpan.FromHours(24);

    private readonly List<ReturnLine> _lines = [];
    private readonly List<string> _photoUrls = [];

    private ReturnRequest() : base(ReturnRequestId.Empty) { ReasonNote = string.Empty; }

    private ReturnRequest(ReturnRequestId id, Guid orderId, Guid? customerId, ReturnReason reason,
        string? reasonNote, RefundDestination destination, string currencyCode) : base(id)
    {
        OrderId = orderId;
        CustomerId = customerId;
        Reason = reason;
        ReasonNote = reasonNote?.Trim() ?? string.Empty;
        Destination = destination;
        CurrencyCode = currencyCode;
        Status = ReturnStatus.Requested;
        RequestedAt = DateTimeOffset.UtcNow;
    }

    public Guid OrderId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public ReturnReason Reason { get; private set; }
    public string ReasonNote { get; private set; }
    public RefundDestination Destination { get; private set; }
    public string CurrencyCode { get; private set; } = "IRR";
    public ReturnStatus Status { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public DateTimeOffset? InspectedAt { get; private set; }
    public DateTimeOffset? RefundedAt { get; private set; }
    public string? DecisionNote { get; private set; }
    public string? InspectionNote { get; private set; }
    public decimal RefundAmount { get; private set; }
    public decimal ShippingRefund { get; private set; }
    /// <summary>
    /// What the order charged for shipping, captured at request time. D-07 refunds it only when the
    /// shop is at fault, so the amount is kept here and applied by <see cref="Inspect"/>.
    /// </summary>
    public decimal ShippingFee { get; private set; }
    public string? RefundReference { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyList<ReturnLine> Lines => _lines;
    public IReadOnlyList<string> PhotoUrls => _photoUrls;

    /// <summary>D-07: shipping comes back only when the shop is at fault.</summary>
    public bool IsShopFault => Reason is ReturnReason.Defective or ReturnReason.WrongItem or ReturnReason.Damaged;

    /// <summary>D-06: food and perishable goods are only returnable for a defect, a wrong item or damage.</summary>
    public bool RequiresEvidence => IsShopFault;

    public decimal LinesRefundTotal => _lines.Sum(line => line.RefundableAmount);

    public static ReturnRequest Create(Guid orderId, Guid? customerId, ReturnReason reason, string? reasonNote,
        RefundDestination destination, string currencyCode)
    {
        if (orderId == Guid.Empty) throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "شناسهٔ سفارش لازم است.");
        if (string.IsNullOrWhiteSpace(currencyCode)) throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "واحد پول سفارش لازم است.");
        return new ReturnRequest(ReturnRequestId.New(), orderId, customerId, reason, reasonNote, destination, currencyCode.Trim().ToUpperInvariant());
    }

    /// <summary>
    /// Adds one line to the return. The caller passes the order's own numbers, so a client can never
    /// invent a quantity or a price that the order did not contain.
    /// </summary>
    public void AddLine(Guid productId, string productName, decimal quantity, decimal boughtQuantity,
        decimal paidLineTotal, bool nonReturnable = false)
    {
        if (Status != ReturnStatus.Requested)
            throw DomainException.Conflict(ErrorCodes.ReturnInvalidTransition, "پس از بررسی، اقلام مرجوعی قابل تغییر نیست.");
        // D-06 carve-out: food, perishable, hygiene and personalised goods come back only for a
        // defect, a wrong item or damage. The flag is copied onto the order line at purchase time,
        // so the policy that applied when the customer bought is the policy that applies here.
        if (nonReturnable && !IsShopFault)
            throw DomainException.Conflict(ErrorCodes.ReturnNotReturnable,
                $"«{productName}» قابل مرجوع‌کردن نیست؛ فقط در صورت معیوب، اشتباه یا آسیب‌دیده بودن پذیرفته می‌شود.");
        if (productId == Guid.Empty) throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "شناسهٔ کالا لازم است.");
        if (quantity <= 0) throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "مقدار مرجوعی باید بزرگ‌تر از صفر باشد.");
        if (boughtQuantity <= 0) throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "مقدار خریداری‌شده نامعتبر است.");
        if (quantity > boughtQuantity)
            throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "مقدار مرجوعی نمی‌تواند از مقدار خریداری‌شده بیشتر باشد.");
        if (paidLineTotal < 0) throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "مبلغ پرداختی خط نامعتبر است.");
        if (_lines.Any(line => line.ProductId == productId))
            throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "این کالا قبلاً به مرجوعی اضافه شده است.");

        _lines.Add(ReturnLine.Create(productId, productName, quantity, boughtQuantity, paidLineTotal));
    }

    public void AddPhoto(string url)
    {
        if (Status != ReturnStatus.Requested)
            throw DomainException.Conflict(ErrorCodes.ReturnInvalidTransition, "پس از بررسی، تصاویر قابل تغییر نیستند.");
        if (string.IsNullOrWhiteSpace(url)) throw DomainException.Invalid(ErrorCodes.ReturnEvidenceRequired, "نشانی تصویر لازم است.");
        var cleaned = url.Trim();
        if (!_photoUrls.Contains(cleaned)) _photoUrls.Add(cleaned);
    }

    /// <summary>
    /// D-06: the window and the evidence rule are checked here, at request time, against the real
    /// delivery timestamp the order reports.
    /// </summary>
    public void EnsureEligible(DateTimeOffset? deliveredAt, DateTimeOffset now)
    {
        if (deliveredAt is null)
            throw DomainException.Conflict(ErrorCodes.ReturnWindowClosed, "سفارش هنوز تحویل نشده است؛ پس از تحویل می‌توانید مرجوعی ثبت کنید.");
        if (now - deliveredAt.Value > ReturnWindow)
            throw DomainException.Conflict(ErrorCodes.ReturnWindowClosed, "مهلت ۷ روزهٔ مرجوعی این سفارش تمام شده است.");
        if (RequiresEvidence)
        {
            if (now - deliveredAt.Value > DamageReportWindow)
                throw DomainException.Conflict(ErrorCodes.ReturnWindowClosed,
                    "برای کالای معیوب، اشتباه یا آسیب‌دیده باید حداکثر ۲۴ ساعت پس از تحویل گزارش دهید.");
            if (_photoUrls.Count == 0)
                throw DomainException.Invalid(ErrorCodes.ReturnEvidenceRequired, "برای این نوع مرجوعی، تصویر کالا الزامی است.");
        }
        if (_lines.Count == 0)
            throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "حداقل یک کالا برای مرجوعی انتخاب کنید.");
    }

    public void Approve(string? note)
    {
        ReturnStatusMachine.EnsureCanTransition(Status, ReturnStatus.Approved);
        Status = ReturnStatus.Approved;
        DecisionNote = note?.Trim();
        DecidedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(string note)
    {
        ReturnStatusMachine.EnsureCanTransition(Status, ReturnStatus.Rejected);
        if (string.IsNullOrWhiteSpace(note))
            throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "دلیل رد مرجوعی را بنویسید.");
        Status = ReturnStatus.Rejected;
        DecisionNote = note.Trim();
        DecidedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        ReturnStatusMachine.EnsureCanTransition(Status, ReturnStatus.Canceled);
        Status = ReturnStatus.Canceled;
        DecidedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// The inspection fixes the refundable amount. It can only go down: a customer is never refunded
    /// more than what the returned lines were paid for (D-07).
    /// </summary>
    public void Inspect(string? note, decimal? approvedLinesAmount = null)
    {
        ReturnStatusMachine.EnsureCanTransition(Status, ReturnStatus.Inspected);
        var ceiling = LinesRefundTotal;
        var amount = approvedLinesAmount ?? ceiling;
        if (amount < 0) throw DomainException.Invalid(ErrorCodes.RefundExceedsPaid, "مبلغ بازپرداخت نمی‌تواند منفی باشد.");
        if (amount > ceiling)
            throw DomainException.Conflict(ErrorCodes.RefundExceedsPaid,
                $"مبلغ بازپرداخت نمی‌تواند از مبلغ پرداختی ({ceiling:0} {CurrencyCode}) بیشتر باشد.");

        RefundAmount = amount;
        // D-07: shipping is refunded only when the shop is at fault, and never more than was charged.
        ShippingRefund = IsShopFault ? decimal.Round(ShippingFee, 0, MidpointRounding.AwayFromZero) : 0;
        InspectionNote = note?.Trim();
        InspectedAt = DateTimeOffset.UtcNow;
        Status = ReturnStatus.Inspected;
    }

    /// <summary>Records the money movement. The payment module performs it; the aggregate only guards it.</summary>
    public void MarkRefunded(string reference)
    {
        ReturnStatusMachine.EnsureCanTransition(Status, ReturnStatus.Refunded);
        if (string.IsNullOrWhiteSpace(reference))
            throw DomainException.Invalid(ErrorCodes.RefundExceedsPaid, "شناسهٔ تراکنش بازپرداخت لازم است.");
        RefundReference = reference.Trim();
        RefundedAt = DateTimeOffset.UtcNow;
        Status = ReturnStatus.Refunded;
    }

    /// <summary>
    /// Records what the order charged for shipping. The refund itself is decided at inspection, so a
    /// change-of-mind return never gets the shipping back (D-07).
    /// </summary>
    public void SetShippingFee(decimal shippingFee)
    {
        if (shippingFee < 0) throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "هزینهٔ ارسال نامعتبر است.");
        ShippingFee = decimal.Round(shippingFee, 0, MidpointRounding.AwayFromZero);
    }

    public decimal TotalRefund => RefundAmount + ShippingRefund;
}
