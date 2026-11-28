using OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Returns.Domain.ReturnRequests;

/// <summary>
/// The one transition table for a return, in the same shape as <c>OrderStatusMachine</c>: every
/// method on the aggregate goes through it, so an illegal jump cannot be persisted and the API can
/// answer with one stable code.
/// </summary>
public static class ReturnStatusMachine
{
    private static readonly Dictionary<ReturnStatus, ReturnStatus[]> Allowed = new()
    {
        [ReturnStatus.Requested] = [ReturnStatus.Approved, ReturnStatus.Rejected, ReturnStatus.Canceled],
        [ReturnStatus.Approved] = [ReturnStatus.Inspected, ReturnStatus.Canceled],
        [ReturnStatus.Inspected] = [ReturnStatus.Refunded],
        [ReturnStatus.Rejected] = [],
        [ReturnStatus.Refunded] = [],
        [ReturnStatus.Canceled] = []
    };

    public static bool CanTransition(ReturnStatus from, ReturnStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static void EnsureCanTransition(ReturnStatus from, ReturnStatus to)
    {
        if (CanTransition(from, to)) return;
        throw DomainException.Conflict(ErrorCodes.ReturnInvalidTransition,
            $"گذار وضعیت مرجوعی از «{Title(from)}» به «{Title(to)}» مجاز نیست.");
    }

    public static bool IsFinal(ReturnStatus status) =>
        status is ReturnStatus.Rejected or ReturnStatus.Refunded or ReturnStatus.Canceled;

    public static string Title(ReturnStatus status) => status switch
    {
        ReturnStatus.Requested => "ثبت‌شده",
        ReturnStatus.Approved => "تأییدشده",
        ReturnStatus.Rejected => "ردشده",
        ReturnStatus.Inspected => "بازرسی‌شده",
        ReturnStatus.Refunded => "بازپرداخت‌شده",
        ReturnStatus.Canceled => "لغوشده",
        _ => status.ToString()
    };
}
