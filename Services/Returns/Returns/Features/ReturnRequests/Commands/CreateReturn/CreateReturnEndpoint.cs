using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;
using OnlineShop.Services.Returns.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using System.Security.Claims;

namespace OnlineShop.Services.Returns.Features.ReturnRequests.Commands.CreateReturn;

/// <summary>
/// D-06: a customer asks to return part of an order. The order's own lines and paid amounts are the
/// only source of truth for quantity and money, so a client cannot inflate a refund.
/// </summary>
internal static class CreateReturnEndpoint
{
    internal static IEndpointRouteBuilder MapCreateReturnEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/returns", HandleAsync)
            .RequireAuthorization("Customer")
            .RequireRateLimiting("public-write");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(CreateReturnRequest request, ClaimsPrincipal principal,
        IOrderReturnReader orders, IReturnsDbContext db, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
            return Results.Forbid();

        var order = await orders.GetAsync(request.OrderId, customerId, cancellationToken);
        if (order is null) return Results.NotFound();

        var now = DateTimeOffset.UtcNow;
        var entity = ReturnRequest.Create(order.OrderId, customerId, request.Reason, request.ReasonNote,
            request.Destination, order.CurrencyCode);

        foreach (var line in request.Lines ?? [])
        {
            var orderLine = order.Lines.FirstOrDefault(candidate => candidate.ProductId == line.ProductId);
            if (orderLine is null)
                throw DomainException.Invalid(ErrorCodes.ReturnLineInvalid, "این کالا در سفارش وجود ندارد.");
            entity.AddLine(orderLine.ProductId, orderLine.ProductName, line.Quantity, orderLine.Quantity,
                orderLine.PaidLineTotal, orderLine.NonReturnable);
        }

        foreach (var photo in request.PhotoUrls ?? [])
            entity.AddPhoto(photo);

        entity.EnsureEligible(order.DeliveredAt, now);
        entity.SetShippingFee(order.ShippingFee);

        db.Set<ReturnRequest>().Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/returns/{entity.Id.Value}", entity.ToResponse(now));
    }
}
