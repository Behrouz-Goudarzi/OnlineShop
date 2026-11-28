using OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;

namespace OnlineShop.Services.Returns.Features.ReturnRequests;

public sealed record ReturnLineRequest(Guid ProductId, decimal Quantity);

public sealed record CreateReturnRequest(
    Guid OrderId,
    ReturnReason Reason,
    string? ReasonNote,
    RefundDestination Destination,
    IReadOnlyList<ReturnLineRequest> Lines,
    IReadOnlyList<string>? PhotoUrls = null);

public sealed record ApproveReturnRequest(string? Note);
public sealed record RejectReturnRequest(string Note);
public sealed record InspectReturnRequest(string? Note, decimal? ApprovedLinesAmount);
public sealed record RefundReturnRequest(string? Note);

public sealed record ReturnLineResponse(Guid ProductId, string ProductName, decimal Quantity,
    decimal BoughtQuantity, decimal PaidLineTotal, decimal RefundableAmount);

public sealed record ReturnResponse(
    Guid Id,
    Guid OrderId,
    string Status,
    string StatusTitle,
    string Reason,
    string ReasonTitle,
    string? ReasonNote,
    string Destination,
    string Currency,
    DateTimeOffset RequestedAt,
    DateTimeOffset? DecidedAt,
    DateTimeOffset? InspectedAt,
    DateTimeOffset? RefundedAt,
    string? DecisionNote,
    string? InspectionNote,
    decimal RefundAmount,
    decimal ShippingRefund,
    decimal TotalRefund,
    string? RefundReference,
    IReadOnlyList<string> PhotoUrls,
    IReadOnlyList<ReturnLineResponse> Lines,
    /// <summary>Days since the request was opened; the admin queue sorts on it (SLA age).</summary>
    int AgeDays);

public sealed record ReturnPage(IReadOnlyList<ReturnResponse> Items, int Page, int PageSize, int TotalCount);

internal static class ReturnMappings
{
    internal static string ReasonTitle(ReturnReason reason) => reason switch
    {
        ReturnReason.CustomerChangedMind => "انصراف از خرید",
        ReturnReason.Defective => "کالای معیوب",
        ReturnReason.WrongItem => "کالای اشتباه",
        ReturnReason.Damaged => "کالای آسیب‌دیده",
        ReturnReason.LateDelivery => "تأخیر در تحویل",
        _ => "سایر"
    };

    internal static ReturnResponse ToResponse(this Domain.ReturnRequests.ReturnRequest request, DateTimeOffset now) =>
        new(request.Id.Value,
            request.OrderId,
            request.Status.ToString(),
            Domain.ReturnRequests.ReturnStatusMachine.Title(request.Status),
            request.Reason.ToString(),
            ReasonTitle(request.Reason),
            request.ReasonNote,
            request.Destination.ToString(),
            request.CurrencyCode,
            request.RequestedAt,
            request.DecidedAt,
            request.InspectedAt,
            request.RefundedAt,
            request.DecisionNote,
            request.InspectionNote,
            request.RefundAmount,
            request.ShippingRefund,
            request.TotalRefund,
            request.RefundReference,
            request.PhotoUrls.ToArray(),
            request.Lines.Select(line => new ReturnLineResponse(line.ProductId, line.ProductName, line.Quantity,
                line.BoughtQuantity, line.PaidLineTotal, line.RefundableAmount)).ToArray(),
            Math.Max(0, (int)Math.Floor((now - request.RequestedAt).TotalDays)));
}
