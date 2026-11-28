using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;
using OnlineShop.Shared.Seedwork.Errors;
using Xunit;

namespace OnlineShop.Domain.Tests;

/// <summary>
/// Pending test IDs turned into real tests: S-RMA-01 (seven-day window), S-RMA-02 (24-hour damage
/// report), S-RMA-03 (photo evidence required), S-RMA-04 (proportional refund), S-RMA-05 (refund
/// never exceeds what was paid), S-RMA-06 (illegal transitions), S-RMA-07 (shipping refunded only
/// on shop fault), S-RMA-08 (non-returnable goods), S-RMA-09 (idempotent refund marking).
/// </summary>
public sealed class ReturnRequestTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid OrderId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static ReturnRequest Request(ReturnReason reason = ReturnReason.CustomerChangedMind,
        RefundDestination destination = RefundDestination.Wallet) =>
        ReturnRequest.Create(OrderId, Guid.NewGuid(), reason, null, destination, "IRR");

    /// <summary>A return with one line: 2 of 4 units returned out of a 400,000 Rial line.</summary>
    private static ReturnRequest WithLine(ReturnReason reason = ReturnReason.CustomerChangedMind,
        decimal quantity = 2, decimal bought = 4, decimal paid = 400_000)
    {
        var request = Request(reason);
        request.AddLine(ProductId, "زعفران سرگل", quantity, bought, paid);
        return request;
    }

    [Fact] // S-RMA-01
    public void Rejects_a_request_after_the_seven_day_window()
    {
        var request = WithLine();
        var delivered = Now - TimeSpan.FromDays(8);

        var error = Assert.Throws<DomainException>(() => request.EnsureEligible(delivered, Now));

        Assert.Equal(ErrorCodes.ReturnWindowClosed, error.Code);
    }

    [Fact] // S-RMA-01
    public void Accepts_a_request_inside_the_seven_day_window()
    {
        var request = WithLine();

        request.EnsureEligible(Now - TimeSpan.FromDays(6), Now);

        Assert.Equal(ReturnStatus.Requested, request.Status);
    }

    [Fact] // S-RMA-01
    public void Rejects_a_request_for_an_order_that_was_never_delivered()
    {
        var request = WithLine();

        var error = Assert.Throws<DomainException>(() => request.EnsureEligible(null, Now));

        Assert.Equal(ErrorCodes.ReturnWindowClosed, error.Code);
    }

    [Fact] // S-RMA-02
    public void A_damaged_item_reported_after_24_hours_is_rejected()
    {
        var request = WithLine(ReturnReason.Damaged);
        request.AddPhoto("/uploads/returns/box.jpg");

        var error = Assert.Throws<DomainException>(() =>
            request.EnsureEligible(Now - TimeSpan.FromHours(25), Now));

        Assert.Equal(ErrorCodes.ReturnWindowClosed, error.Code);
    }

    [Fact] // S-RMA-02
    public void A_damaged_item_reported_inside_24_hours_is_accepted()
    {
        var request = WithLine(ReturnReason.Damaged);
        request.AddPhoto("/uploads/returns/box.jpg");

        request.EnsureEligible(Now - TimeSpan.FromHours(3), Now);

        Assert.Equal(ReturnStatus.Requested, request.Status);
    }

    [Fact] // S-RMA-03
    public void A_defective_item_needs_a_photo()
    {
        var request = WithLine(ReturnReason.Defective);

        var error = Assert.Throws<DomainException>(() => request.EnsureEligible(Now.AddHours(-1), Now));

        Assert.Equal(ErrorCodes.ReturnEvidenceRequired, error.Code);
    }

    [Fact] // S-RMA-03
    public void A_change_of_mind_return_needs_no_photo()
    {
        var request = WithLine();

        request.EnsureEligible(Now.AddHours(-1), Now);

        Assert.Empty(request.PhotoUrls);
    }

    [Fact] // S-RMA-04
    public void The_refund_is_proportional_to_the_returned_quantity()
    {
        var request = WithLine(quantity: 1, bought: 4, paid: 400_000);

        Assert.Equal(100_000, request.LinesRefundTotal);
    }

    [Fact] // S-RMA-04
    public void The_proportional_refund_rounds_half_up_to_whole_rial()
    {
        // 1 of 3 units out of 100 Rial is 33.33…, which must become 33 and never 34.
        var request = WithLine(quantity: 1, bought: 3, paid: 100);

        Assert.Equal(33, request.LinesRefundTotal);
    }

    [Fact] // S-RMA-05
    public void Inspection_cannot_approve_more_than_the_lines_were_paid()
    {
        var request = WithLine(quantity: 2, bought: 4, paid: 400_000);
        request.Approve(null);

        var error = Assert.Throws<DomainException>(() => request.Inspect(null, 300_000));

        Assert.Equal(ErrorCodes.RefundExceedsPaid, error.Code);
    }

    [Fact] // S-RMA-05
    public void Inspection_can_approve_less_than_the_lines_were_paid()
    {
        var request = WithLine(quantity: 2, bought: 4, paid: 400_000);
        request.Approve(null);

        request.Inspect("یک قلم سالم نبود", 150_000);

        Assert.Equal(150_000, request.RefundAmount);
        Assert.Equal(ReturnStatus.Inspected, request.Status);
    }

    [Fact] // S-RMA-06
    public void A_return_cannot_be_inspected_before_it_is_approved()
    {
        var request = WithLine();

        var error = Assert.Throws<DomainException>(() => request.Inspect(null));

        Assert.Equal(ErrorCodes.ReturnInvalidTransition, error.Code);
    }

    [Fact] // S-RMA-06
    public void A_return_cannot_be_refunded_before_inspection()
    {
        var request = WithLine();
        request.Approve(null);

        var error = Assert.Throws<DomainException>(() => request.MarkRefunded("wallet:abc"));

        Assert.Equal(ErrorCodes.ReturnInvalidTransition, error.Code);
    }

    [Fact] // S-RMA-06
    public void A_rejected_return_cannot_be_approved_afterwards()
    {
        var request = WithLine();
        request.Reject("خارج از شرایط");

        var error = Assert.Throws<DomainException>(() => request.Approve(null));

        Assert.Equal(ErrorCodes.ReturnInvalidTransition, error.Code);
    }

    [Fact] // S-RMA-06
    public void A_rejection_needs_a_reason()
    {
        var request = WithLine();

        Assert.Throws<DomainException>(() => request.Reject("   "));
    }

    [Fact] // S-RMA-06
    public void Lines_cannot_be_added_after_the_return_is_approved()
    {
        var request = WithLine();
        request.Approve(null);

        var error = Assert.Throws<DomainException>(() =>
            request.AddLine(Guid.NewGuid(), "کالای دوم", 1, 1, 10_000));

        Assert.Equal(ErrorCodes.ReturnInvalidTransition, error.Code);
    }

    [Fact] // S-RMA-07
    public void Shipping_is_not_refunded_for_a_change_of_mind()
    {
        var request = WithLine();
        request.SetShippingFee(50_000);
        request.Approve(null);

        request.Inspect(null);

        Assert.Equal(0, request.ShippingRefund);
        Assert.Equal(request.LinesRefundTotal, request.TotalRefund);
    }

    [Fact] // S-RMA-07
    public void Shipping_is_refunded_when_the_shop_is_at_fault()
    {
        var request = WithLine(ReturnReason.Damaged);
        request.AddPhoto("/uploads/returns/broken.jpg");
        request.SetShippingFee(50_000);
        request.Approve(null);

        request.Inspect(null);

        Assert.Equal(50_000, request.ShippingRefund);
        Assert.Equal(request.LinesRefundTotal + 50_000, request.TotalRefund);
    }

    [Fact] // S-RMA-08
    public void A_non_returnable_item_is_rejected_for_a_change_of_mind()
    {
        var request = Request(ReturnReason.CustomerChangedMind);

        var error = Assert.Throws<DomainException>(() =>
            request.AddLine(ProductId, "ماست تازه", 1, 1, 80_000, nonReturnable: true));

        Assert.Equal(ErrorCodes.ReturnNotReturnable, error.Code);
    }

    [Fact] // S-RMA-08
    public void A_non_returnable_item_is_accepted_when_it_is_defective()
    {
        var request = Request(ReturnReason.Defective);

        request.AddLine(ProductId, "ماست تازه", 1, 1, 80_000, nonReturnable: true);

        Assert.Single(request.Lines);
    }

    [Fact] // S-RMA-09
    public void Marking_the_same_return_refunded_twice_is_rejected_by_the_state_machine()
    {
        var request = WithLine();
        request.Approve(null);
        request.Inspect(null);
        request.MarkRefunded("wallet:first");

        Assert.Throws<DomainException>(() => request.MarkRefunded("wallet:second"));
        Assert.Equal("wallet:first", request.RefundReference);
    }

    [Fact] // S-RMA-09
    public void A_refund_needs_a_reference()
    {
        var request = WithLine();
        request.Approve(null);
        request.Inspect(null);

        Assert.Throws<DomainException>(() => request.MarkRefunded(" "));
    }

    [Fact] // S-RMA-04
    public void A_line_cannot_return_more_than_was_bought()
    {
        var request = Request();

        Assert.Throws<DomainException>(() => request.AddLine(ProductId, "زعفران", 5, 4, 400_000));
    }

    [Fact] // S-RMA-04
    public void A_line_quantity_must_be_positive()
    {
        var request = Request();

        Assert.Throws<DomainException>(() => request.AddLine(ProductId, "زعفران", 0, 4, 400_000));
    }

    [Fact] // S-RMA-04
    public void The_same_product_cannot_be_returned_twice_in_one_request()
    {
        var request = WithLine();

        Assert.Throws<DomainException>(() => request.AddLine(ProductId, "زعفران", 1, 4, 400_000));
    }

    [Fact] // S-RMA-03
    public void A_return_with_no_lines_is_rejected()
    {
        var request = Request();

        Assert.Throws<DomainException>(() => request.EnsureEligible(Now.AddHours(-1), Now));
    }

    [Fact] // S-RMA-07
    public void A_negative_shipping_fee_is_rejected()
    {
        var request = WithLine();

        Assert.Throws<DomainException>(() => request.SetShippingFee(-1));
    }

    [Fact] // S-RMA-06
    public void The_customer_can_cancel_an_approved_return()
    {
        var request = WithLine();
        request.Approve(null);

        request.Cancel();

        Assert.Equal(ReturnStatus.Canceled, request.Status);
    }

    [Fact] // S-RMA-08
    public void The_return_policy_is_copied_onto_the_order_line_at_purchase_time()
    {
        var order = OnlineShop.Services.Orders.Domain.Orders.Order.Create(null, "مشتری",
            OnlineShop.Shared.Seedwork.ValueObjects.Currency.IRR);

        order.AddLine(OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.CatalogProductId.From(ProductId),
            "ماست تازه", 80_000, 1, 0, nonReturnable: true);

        var line = Assert.Single(order.Lines);
        Assert.True(line.NonReturnable);
    }

    [Fact] // S-RMA-08
    public void An_ordinary_goods_line_is_returnable_by_default()
    {
        var order = OnlineShop.Services.Orders.Domain.Orders.Order.Create(null, "مشتری",
            OnlineShop.Shared.Seedwork.ValueObjects.Currency.IRR);

        order.AddLine(OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.CatalogProductId.From(ProductId),
            "زعفران سرگل", 400_000, 1);

        Assert.False(Assert.Single(order.Lines).NonReturnable);
    }
}
