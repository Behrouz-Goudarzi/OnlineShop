using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Inventory.Persistence;

namespace OnlineShop.Services.Inventory.Features.Purchasing.Commands.ReceivePurchaseReceipt;

internal static class ReceivePurchaseReceiptEndpoint
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/inventory/purchase-receipts/{receiptId:guid}/receive", ReceivePurchaseReceiptHandler.HandleAsync).WithName("ReceivePurchaseReceipt");
        return endpoints;
    }
}
