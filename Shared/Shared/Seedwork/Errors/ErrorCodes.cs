namespace OnlineShop.Shared.Seedwork.Errors;

/// <summary>
/// Stable, machine-readable error codes. A client switches on these; the Persian message is
/// free to change. Codes are dotted <c>area.reason</c> and never reused for a different meaning.
/// </summary>
public static class ErrorCodes
{
    // Generic request shape
    public const string RequestInvalid = "request.invalid";
    public const string RequestUnknownField = "request.unknown_field";
    public const string ResourceNotFound = "resource.not_found";
    public const string ConcurrencyConflict = "request.concurrency_conflict";
    /// <summary>D-21: the same Idempotency-Key arrived with a different request body.</summary>
    public const string IdempotencyKeyReused = "idempotency.key_reused";
    public const string Unexpected = "server.unexpected";

    // Catalog
    public const string CatalogProductUnavailable = "catalog.product_unavailable";
    public const string CatalogPublishIncomplete = "catalog.publish_incomplete";
    public const string CatalogSlugConflict = "catalog.slug_conflict";
    public const string CatalogConcurrencyConflict = "product.concurrency_conflict";

    // Cart and pricing
    public const string CartQuantityInvalid = "cart.quantity_invalid";
    public const string CartProductUnavailable = "cart.product_unavailable";
    public const string PricingPriceChanged = "pricing.price_changed";
    public const string PricingShippingChanged = "pricing.shipping_changed";
    public const string CouponInvalid = "coupon.invalid";
    public const string CouponUsageLimit = "coupon.usage_limit";

    // Inventory
    public const string InventoryInsufficientStock = "inventory.insufficient_stock";
    public const string InventoryReservedConflict = "inventory.reserved_conflict";
    public const string InventoryTransferPartial = "inventory.transfer_partial";

    // Orders
    public const string OrderInvalidTransition = "order.invalid_transition";
    public const string OrderConcurrencyConflict = "order.concurrency_conflict";
    public const string OrderCancelPartialNotAllowed = "order.cancel_partial_not_allowed";
    public const string OrderPartialFulfilment = "order.partial_fulfilment";
    public const string OrderShipmentQuantityInvalid = "order.shipment_quantity_invalid";
    public const string OrderNoteInvalid = "order.note_invalid";

    // Payments
    public const string PaymentPending = "payment.pending";
    public const string PaymentOrderAlreadyPaid = "payment.order_already_paid";
    public const string PaymentAmountMismatch = "payment.amount_mismatch";
    public const string PaymentInvalidSignature = "payment.invalid_signature";
    public const string PaymentLateAccepted = "payment.late_accepted";
    public const string PaymentDuplicateRefunded = "payment.duplicate_refunded";
    public const string PaymentGatewayUnavailable = "payment.gateway_unavailable";
    public const string PaymentSplitFailed = "payment.split_failed";

    // Shipping
    public const string ShippingAddressInvalid = "shipping.address_invalid";
    public const string ShippingSlotFull = "shipping.slot_full";
    public const string ShippingZoneIncomplete = "shipping.zone_incomplete";

    // Returns and wallet
    public const string ReturnWindowClosed = "return.window_closed";
    public const string ReturnNotReturnable = "return.not_returnable";
    public const string ReturnAlreadyRefunded = "return.already_refunded";
    public const string ReturnInvalidTransition = "return.invalid_transition";
    public const string ReturnFinancialConfirmationRequired = "return.financial_confirmation_required";
    public const string ReturnLineInvalid = "return.line_invalid";
    public const string ReturnEvidenceRequired = "return.evidence_required";
    public const string RefundExceedsPaid = "refund.exceeds_paid";
    public const string WalletInsufficientBalance = "wallet.insufficient_balance";

    // Accounting
    public const string AccountingUnbalanced = "accounting.unbalanced";
    public const string AccountingPeriodClosed = "accounting.period_closed";
    public const string AccountingEntryPosted = "accounting.entry_posted";

    // Identity and security
    public const string AuthTooManyAttempts = "auth.too_many_attempts";
    public const string AuthOtpThrottled = "auth.otp_throttled";
    public const string AuthAccountDisabled = "auth.account_disabled";
    public const string AuthPhoneChangeRequiresVerification = "auth.phone_change_requires_verification";
    public const string AuthImpersonationReadOnly = "auth.impersonation_read_only";
    public const string UploadTypeNotAllowed = "upload.type_not_allowed";

    // Content
    public const string ContentSlugConflict = "content.slug_conflict";

    /// <summary>§10: a stock-keeping unit is one per catalogue, compared normalized.</summary>
    public const string CatalogSkuConflict = "catalog.sku_conflict";
}
