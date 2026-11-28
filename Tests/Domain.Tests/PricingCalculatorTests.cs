using OnlineShop.Services.Orders.Domain.Orders;
using OrderCatalogProductId = OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.CatalogProductId;
using OnlineShop.Shared.Seedwork.Pricing;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class PricingCalculatorTests
{
    private static PricingOptions Options(decimal taxRate = 0, decimal freeShippingThreshold = 0,
        decimal minimumLineTotal = 0, int maxQuantityPerOrder = 0) => new()
    {
        PricesIncludeTax = true,
        DefaultTaxRate = taxRate,
        FreeShippingThreshold = freeShippingThreshold,
        MinimumLineTotal = minimumLineTotal,
        MaxQuantityPerOrder = maxQuantityPerOrder,
        RepriceOnCheckout = true
    };

    private static PricingLineInput Line(decimal unitPrice, decimal quantity,
        IReadOnlyList<CatalogQuantityDiscountTier>? tiers = null, decimal minimum = 1, decimal increment = 1,
        decimal maximum = 1_000_000, decimal? expectedUnitPrice = null) =>
        new(Guid.NewGuid(), "برنج ایرانی", unitPrice, quantity, false, minimum, increment, maximum, tiers,
            null, expectedUnitPrice);

    [Fact]
    public void QuantityTierDiscountAppliesAtItsThreshold()
    {
        var tiers = new[] { new CatalogQuantityDiscountTier(5, 10) };

        var quote = PricingCalculator.Quote([Line(10_000, 5, tiers)], Options());

        var line = Assert.Single(quote.Lines);
        Assert.Equal(50_000, line.Gross);
        Assert.Equal(5_000, line.Discount);
        Assert.Equal(45_000, line.Net);
        Assert.Equal(45_000, quote.Total);
    }

    [Fact]
    public void QuantityBelowTheTierGetsNoDiscount()
    {
        var tiers = new[] { new CatalogQuantityDiscountTier(5, 10) };

        var quote = PricingCalculator.Quote([Line(10_000, 4, tiers)], Options());

        Assert.Equal(0, Assert.Single(quote.Lines).Discount);
    }

    [Fact]
    public void RoundingIsHalfUpPerLine()
    {
        var tiers = new[] { new CatalogQuantityDiscountTier(1, 10) };

        // 1005 × 10% = 100.5 → 101, so the line pays 904, not 904.5 or 905.
        var quote = PricingCalculator.Quote([Line(1_005, 1, tiers)], Options());

        var line = Assert.Single(quote.Lines);
        Assert.Equal(101, line.Discount);
        Assert.Equal(904, line.Net);
    }

    [Fact]
    public void OrderDiscountIsSpreadProportionallyAndSumsExactly()
    {
        var quote = PricingCalculator.Quote(
            [Line(30_000, 1), Line(70_000, 1)],
            Options(),
            orderDiscount: 10_001);

        Assert.Equal(10_001, quote.Lines.Sum(line => line.OrderDiscount));
        Assert.Equal(10_001, quote.OrderDiscount);
        Assert.Equal(3_000, quote.Lines[0].OrderDiscount);
        Assert.Equal(7_001, quote.Lines[1].OrderDiscount);
        Assert.Equal(89_999, quote.Total);
    }

    [Fact]
    public void RoundingRemainderNeverExceedsTheRequestedDiscount()
    {
        // Two equal lines and a 1 Rial discount: a naive half-up split would allocate 1 + 1.
        var quote = PricingCalculator.Quote([Line(1, 1), Line(1, 1)], Options(), orderDiscount: 1);

        Assert.Equal(1, quote.Lines.Sum(line => line.OrderDiscount));
    }

    [Fact]
    public void TaxIsExtractedFromTheTaxInclusiveNet()
    {
        // 10,900 inclusive at 9% contains 900 of VAT.
        var quote = PricingCalculator.Quote([Line(10_900, 1)], Options(taxRate: 0.09m));

        Assert.Equal(900, Assert.Single(quote.Lines).Tax);
        Assert.Equal(900, quote.Tax);
        Assert.Equal(10_900, quote.Total);
        Assert.True(quote.PricesIncludeTax);
    }

    [Fact]
    public void FreeShippingThresholdRemovesTheFee()
    {
        var quote = PricingCalculator.Quote([Line(50_000, 1)], Options(freeShippingThreshold: 50_000), shippingFee: 30_000);

        Assert.Equal(0, quote.Shipping);
        Assert.Equal(50_000, quote.Total);
    }

    [Fact]
    public void ShippingIsChargedBelowTheThreshold()
    {
        var quote = PricingCalculator.Quote([Line(49_000, 1)], Options(freeShippingThreshold: 50_000), shippingFee: 30_000);

        Assert.Equal(30_000, quote.Shipping);
        Assert.Equal(79_000, quote.Total);
    }

    [Fact]
    public void TotalNeverGoesBelowZero()
    {
        var quote = PricingCalculator.Quote([Line(1_000, 1)], Options(), orderDiscount: 999_999);

        Assert.Equal(0, quote.Total);
        Assert.Equal(1_000, quote.Discount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(1.5)]
    public void InvalidQuantityIsRejectedWithAStableCode(decimal quantity)
    {
        var error = Assert.Throws<DomainException>(() => PricingCalculator.Quote([Line(1_000, quantity)], Options()));

        Assert.Equal(ErrorCodes.CartQuantityInvalid, error.Code);
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public void QuantityMustFollowTheConfiguredIncrement()
    {
        var error = Assert.Throws<DomainException>(() =>
            PricingCalculator.Quote([Line(1_000, 150, minimum: 100, increment: 100)], Options()));

        Assert.Equal(ErrorCodes.CartQuantityInvalid, error.Code);
    }

    [Fact]
    public void PerOrderQuantityLimitIsEnforced()
    {
        var error = Assert.Throws<DomainException>(() =>
            PricingCalculator.Quote([Line(1_000, 5)], Options(maxQuantityPerOrder: 3)));

        Assert.Equal(ErrorCodes.CartQuantityInvalid, error.Code);
    }

    [Fact]
    public void PriceChangeProducesAWarningForTheCustomer()
    {
        var quote = PricingCalculator.Quote([Line(12_000, 1, expectedUnitPrice: 10_000)], Options());

        Assert.True(Assert.Single(quote.Lines).PriceChanged);
        Assert.Single(quote.Warnings);
    }

    [Fact]
    public void RepricingCanBeTurnedOffByConfiguration()
    {
        var options = Options();
        options.RepriceOnCheckout = false;

        var quote = PricingCalculator.Quote([Line(12_000, 1, expectedUnitPrice: 10_000)], options);

        Assert.False(Assert.Single(quote.Lines).PriceChanged);
        Assert.Empty(quote.Warnings);
    }

    [Fact]
    public void MinimumLineTotalFloorsAnAggressiveDiscount()
    {
        var tiers = new[] { new CatalogQuantityDiscountTier(1, 90) };

        var quote = PricingCalculator.Quote([Line(10_000, 1, tiers)], Options(minimumLineTotal: 5_000));

        var line = Assert.Single(quote.Lines);
        Assert.Equal(5_000, line.Net);
        Assert.Equal(5_000, line.Discount);
    }

    [Fact]
    public void EmptyCartIsRejected()
    {
        var error = Assert.Throws<DomainException>(() => PricingCalculator.Quote([], Options()));

        Assert.Equal(ErrorCodes.RequestInvalid, error.Code);
    }

    [Fact]
    public void OrderLineTotalEqualsTheQuoteNet()
    {
        var tiers = new[] { new CatalogQuantityDiscountTier(3, 7) };
        var input = Line(3_333, 3, tiers);

        var quote = PricingCalculator.Quote([input], Options());
        var order = Order.Create("مشتری آزمایشی");
        order.AddLine(
            OrderCatalogProductId.From(input.ProductId),
            input.Name,
            input.UnitPrice,
            input.Quantity,
            PricingCalculator.TierPercent(input.Quantity, tiers));

        Assert.Equal(quote.Lines[0].Net, Assert.Single(order.Lines).Total);
    }
}
