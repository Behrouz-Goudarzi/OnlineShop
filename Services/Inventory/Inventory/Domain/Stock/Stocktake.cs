using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Inventory.Domain.Stock;

/// <summary>Immutable record of a physical count and the ledger correction it produced.</summary>
internal sealed class Stocktake : Entity<StocktakeId>
{
    private readonly List<StocktakeLine> _lines = [];
    private Stocktake(StocktakeId id, StockLocationId locationId, DateTimeOffset countedAt, string reference) : base(id)
    {
        if (locationId.IsEmpty) throw new ArgumentException("Stock location is required.", nameof(locationId));
        LocationId = locationId;
        CountedAt = countedAt;
        if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("Stocktake reference is required.", nameof(reference));
        Reference = reference.Trim();
    }
    private Stocktake() : base(default) { Reference = string.Empty; }
    public StockLocationId LocationId { get; private set; }
    public DateTimeOffset CountedAt { get; private set; }
    public string Reference { get; private set; }
    public IReadOnlyCollection<StocktakeLine> Lines => _lines.AsReadOnly();
    internal static Stocktake Record(StockLocationId locationId, DateTimeOffset countedAt, string reference) =>
        new(StocktakeId.New(), locationId, countedAt, reference);
    internal void AddLine(CatalogProductId productId, decimal systemQuantity, decimal countedQuantity)
    {
        if (systemQuantity < 0 || countedQuantity < 0) throw new ArgumentOutOfRangeException(nameof(countedQuantity));
        if (_lines.Any(line => line.ProductId == productId)) throw new ArgumentException("Duplicate product in stocktake.");
        _lines.Add(StocktakeLine.Create(Id, productId, systemQuantity, countedQuantity));
    }
}

internal sealed class StocktakeLine : Entity<StocktakeLineId>
{
    private StocktakeLine(StocktakeId stocktakeId, CatalogProductId productId, decimal systemQuantity, decimal countedQuantity)
        : base(StocktakeLineId.New())
    {
        StocktakeId = stocktakeId; ProductId = productId; SystemQuantity = systemQuantity;
        CountedQuantity = countedQuantity; Difference = countedQuantity - systemQuantity;
    }
    private StocktakeLine() : base(default) { }
    public StocktakeId StocktakeId { get; private set; }
    public CatalogProductId ProductId { get; private set; }
    public decimal SystemQuantity { get; private set; }
    public decimal CountedQuantity { get; private set; }
    public decimal Difference { get; private set; }
    internal static StocktakeLine Create(StocktakeId id, CatalogProductId productId, decimal systemQuantity, decimal countedQuantity) =>
        new(id, productId, systemQuantity, countedQuantity);
}
