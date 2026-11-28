using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Domain.Transfers;
using OnlineShop.Services.Inventory.Domain.Transfers.Enumerations;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Services.Inventory.Persistence;

namespace OnlineShop.Services.Inventory.Features.Transfers;

internal sealed record CreateTransferRequest(Guid FromLocationId, Guid ToLocationId, string? Note,
    IReadOnlyList<TransferLineRequest> Lines);

internal sealed record TransferLineRequest(Guid ProductId, decimal Quantity);

internal sealed record ReceiveTransferRequest(IReadOnlyList<TransferLineRequest> Lines);

internal sealed record TransferLineResponse(Guid ProductId, decimal RequestedQuantity, decimal ReceivedQuantity,
    decimal Outstanding);

internal sealed record TransferResponse(Guid Id, Guid FromLocationId, Guid ToLocationId, string Status,
    string StatusTitle, string Note, DateTimeOffset RequestedAt, DateTimeOffset? ShippedAt,
    DateTimeOffset? CompletedAt, IReadOnlyList<TransferLineResponse> Lines);

/// <summary>
/// Warehouse transfers between two locations. Shipping writes the outbound ledger rows against the
/// source; each receipt writes inbound rows against the destination. A short delivery leaves the
/// transfer <c>PartiallyReceived</c>, so the missing goods stay visible.
/// </summary>
internal static class StockTransferEndpoints
{
    internal static IEndpointRouteBuilder MapStockTransferEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/inventory/transfers").RequireAuthorization("Warehouse");

        group.MapPost("", CreateAsync);
        group.MapGet("", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/{id:guid}/ship", ShipAsync);
        group.MapPost("/{id:guid}/receive", ReceiveAsync);
        group.MapPost("/{id:guid}/cancel", CancelAsync);
        return endpoints;
    }

    private static async Task<IResult> CreateAsync(CreateTransferRequest request, IInventoryDbContext db,
        CancellationToken cancellationToken)
    {
        if (request.Lines is null || request.Lines.Count == 0)
            return Results.Problem("انتقال باید حداقل یک قلم داشته باشد.", statusCode: StatusCodes.Status400BadRequest);

        var from = new StockLocationId(request.FromLocationId);
        var to = new StockLocationId(request.ToLocationId);
        if (from == to)
            return Results.Problem("مبدأ و مقصد انتقال باید متفاوت باشند.", statusCode: StatusCodes.Status400BadRequest);

        var known = await db.Query<StockLocation>()
            .Where(location => location.Id == from || location.Id == to)
            .CountAsync(cancellationToken);
        if (known != 2)
            return Results.Problem("محل نگهداری مبدأ یا مقصد پیدا نشد.", statusCode: StatusCodes.Status400BadRequest);

        StockTransfer transfer;
        try
        {
            transfer = StockTransfer.Request(from, to, request.Note);
            foreach (var line in request.Lines)
                transfer.AddLine(CatalogProductId.From(line.ProductId), line.Quantity);
        }
        catch (ArgumentException failure)
        {
            return Results.Problem(failure.Message, statusCode: StatusCodes.Status400BadRequest);
        }

        db.Set<StockTransfer>().Add(transfer);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/inventory/transfers/{transfer.Id.Value}", ToResponse(transfer));
    }

    private static async Task<IResult> ListAsync(IInventoryDbContext db, string? status, CancellationToken cancellationToken)
    {
        IQueryable<StockTransfer> query = db.Query<StockTransfer>().Include(transfer => transfer.Lines);
        if (Enum.TryParse<StockTransferStatus>(status, true, out var parsed))
            query = query.Where(transfer => transfer.Status == parsed);

        var rows = await query.OrderByDescending(transfer => transfer.RequestedAt).Take(200).ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(ToResponse).ToArray());
    }

    private static async Task<IResult> GetAsync(Guid id, IInventoryDbContext db, CancellationToken cancellationToken)
    {
        var transfer = await LoadAsync(id, db, cancellationToken);
        return transfer is null ? Results.NotFound() : Results.Ok(ToResponse(transfer));
    }

    private static async Task<IResult> ShipAsync(Guid id, IInventoryDbContext db, CancellationToken cancellationToken)
    {
        var transfer = await LoadAsync(id, db, cancellationToken);
        if (transfer is null) return Results.NotFound();

        // The source must actually hold the goods; a transfer cannot create stock.
        var productIds = transfer.Lines.Select(line => line.ProductId).ToArray();
        var balances = await db.Query<StockLedgerEntry>()
            .Where(entry => entry.LocationId == transfer.FromLocationId && productIds.Contains(entry.ProductId))
            .GroupBy(entry => entry.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Quantity = group.Sum(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value)
            })
            .ToListAsync(cancellationToken);
        var onHand = balances.ToDictionary(row => row.ProductId.Value, row => row.Quantity);

        foreach (var line in transfer.Lines)
        {
            if (onHand.GetValueOrDefault(line.ProductId.Value) < line.RequestedQuantity.Value)
                return Results.Problem($"موجودی مبدأ برای «{line.ProductId.Value}» کافی نیست.",
                    statusCode: StatusCodes.Status409Conflict);
        }

        var now = DateTimeOffset.UtcNow;
        try
        {
            transfer.Ship(now);
        }
        catch (InvalidOperationException failure)
        {
            return Results.Problem(failure.Message, statusCode: StatusCodes.Status409Conflict);
        }

        foreach (var line in transfer.Lines)
            db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(line.ProductId, transfer.FromLocationId,
                -line.RequestedQuantity.Value, StockMovementKind.TransferOut, now, $"Transfer {transfer.Id.Value:N}"));

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToResponse(transfer));
    }

    private static async Task<IResult> ReceiveAsync(Guid id, ReceiveTransferRequest request, IInventoryDbContext db,
        CancellationToken cancellationToken)
    {
        var transfer = await LoadAsync(id, db, cancellationToken);
        if (transfer is null) return Results.NotFound();

        var receipts = (request.Lines ?? [])
            .Select(line => (line.ProductId, line.Quantity))
            .ToArray();

        var now = DateTimeOffset.UtcNow;
        try
        {
            transfer.Receive(receipts, now);
        }
        catch (Exception failure) when (failure is InvalidOperationException or ArgumentException)
        {
            return Results.Problem(failure.Message, statusCode: StatusCodes.Status409Conflict);
        }

        foreach (var (productId, quantity) in receipts)
        {
            db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(CatalogProductId.From(productId),
                transfer.ToLocationId, quantity, StockMovementKind.TransferIn, now, $"Transfer {transfer.Id.Value:N}"));
            await InventoryOutbox.QueueBackInStockIfWaitingAsync(db, productId, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToResponse(transfer));
    }

    private static async Task<IResult> CancelAsync(Guid id, IInventoryDbContext db, CancellationToken cancellationToken)
    {
        var transfer = await LoadAsync(id, db, cancellationToken);
        if (transfer is null) return Results.NotFound();

        try
        {
            transfer.Cancel();
        }
        catch (InvalidOperationException failure)
        {
            return Results.Problem(failure.Message, statusCode: StatusCodes.Status409Conflict);
        }

        // Goods already in transit come back to the source, so cancelling never loses stock.
        if (transfer.ShippedAt is not null)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var line in transfer.Lines.Where(line => line.Outstanding > 0))
                db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(line.ProductId, transfer.FromLocationId,
                    line.Outstanding, StockMovementKind.TransferIn, now, $"Transfer {transfer.Id.Value:N} cancelled"));
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToResponse(transfer));
    }

    private static async Task<StockTransfer?> LoadAsync(Guid id, IInventoryDbContext db, CancellationToken cancellationToken) =>
        await db.Set<StockTransfer>()
            .Include(transfer => transfer.Lines)
            .FirstOrDefaultAsync(transfer => transfer.Id == new StockTransferId(id), cancellationToken);

    private static TransferResponse ToResponse(StockTransfer transfer) =>
        new(transfer.Id.Value, transfer.FromLocationId.Value, transfer.ToLocationId.Value, transfer.Status.ToString(),
            Title(transfer.Status), transfer.Note, transfer.RequestedAt, transfer.ShippedAt, transfer.CompletedAt,
            transfer.Lines.Select(line => new TransferLineResponse(line.ProductId.Value, line.RequestedQuantity.Value,
                line.ReceivedQuantity, line.Outstanding)).ToArray());

    private static string Title(StockTransferStatus status) => status switch
    {
        StockTransferStatus.Requested => "درخواست‌شده",
        StockTransferStatus.InTransit => "در مسیر",
        StockTransferStatus.PartiallyReceived => "دریافت جزئی",
        StockTransferStatus.Received => "دریافت‌شده",
        _ => "لغوشده"
    };
}
