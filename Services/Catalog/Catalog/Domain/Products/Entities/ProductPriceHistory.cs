using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

namespace OnlineShop.Services.Catalog.Domain.Products.Entities;

internal sealed class ProductPriceHistory : Entity<ProductPriceHistoryId>
{
    private ProductPriceHistory(ProductPriceHistoryId id, SalesUnit salesUnit, decimal pricePerUnit,
        DateTimeOffset effectiveFrom, string reason) : base(id)
    {
        SalesUnit = salesUnit;
        PricePerUnit = Guard.Positive(pricePerUnit, nameof(pricePerUnit));
        EffectiveFrom = effectiveFrom;
        Reason = Guard.NotEmpty(reason, nameof(reason));
    }

    public SalesUnit SalesUnit { get; }
    public decimal PricePerUnit { get; }
    public DateTimeOffset EffectiveFrom { get; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string Reason { get; }
    public bool IsCurrent => EffectiveTo is null;

    internal static ProductPriceHistory Create(QuantityPricingPolicy pricingPolicy,
        DateTimeOffset effectiveFrom, string reason) =>
        new(ProductPriceHistoryId.New(), pricingPolicy.SalesUnit, pricingPolicy.PricePerUnit, effectiveFrom, reason);

    internal void Close(DateTimeOffset effectiveTo)
    {
        if (effectiveTo < EffectiveFrom)
            throw new InvalidOperationException("Price history cannot end before it starts.");
        EffectiveTo = effectiveTo;
    }
}
