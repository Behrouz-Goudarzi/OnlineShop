using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;
using OnlineShop.Services.Catalog.Features.Products.Commands.ChangeWeightQuantityPolicy;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class WeightQuantityPolicyTests
{
    [Fact]
    public void Weighted_product_uses_default_weight_and_increment_in_whole_grams()
    {
        var product = Product.Create("پسته", "پستهٔ فله‌ای", 800000m, 75, 500);

        Assert.Equal(75, product.PricingPolicy.DefaultWeightGrams);
        Assert.Equal(500, product.PricingPolicy.WeightStepGrams);
        Assert.Equal(60000m, product.CalculateBasePrice(75));
        Assert.Equal(460000m, product.CalculateBasePrice(575));
    }

    [Fact]
    public void Invalid_price_change_does_not_close_the_current_price_history_entry()
    {
        var product = Product.CreateByPiece("چای", "توضیح", 10_000m);
        var current = Assert.Single(product.PriceHistory);
        var changedAt = DateTimeOffset.UtcNow.AddMinutes(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => product.ChangePrice(0m, effectiveFrom: changedAt));

        Assert.Single(product.PriceHistory);
        Assert.Same(current, Assert.Single(product.PriceHistory));
        Assert.True(current.IsCurrent);
        Assert.Equal(10_000m, product.PricingPolicy.PricePerUnit);
    }

    [Fact]
    public void Successful_price_change_closes_previous_history_and_appends_a_current_entry()
    {
        var product = Product.CreateByPiece("چای", "توضیح", 10_000m);
        var previous = Assert.Single(product.PriceHistory);
        var changedAt = DateTimeOffset.UtcNow.AddMinutes(1);

        product.ChangePrice(12_500m, "supplier update", changedAt);

        var history = product.PriceHistory.OrderBy(item => item.EffectiveFrom).ToArray();
        Assert.Equal(2, history.Length);
        Assert.Same(previous, history[0]);
        Assert.False(previous.IsCurrent);
        Assert.Equal(changedAt, previous.EffectiveTo);
        Assert.True(history[1].IsCurrent);
        Assert.Equal(12_500m, history[1].PricePerUnit);
        Assert.Equal(changedAt, history[1].EffectiveFrom);
        Assert.Equal("supplier update", history[1].Reason);
    }

    [Theory]
    [InlineData(0, 500)]
    [InlineData(75, 0)]
    [InlineData(75.5, 500)]
    [InlineData(75, 500.5)]
    [InlineData(99750, 500)]
    public void Weighted_policy_rejects_nonpositive_fractional_or_out_of_range_grams(decimal defaultWeight, decimal step)
    {
        Assert.ThrowsAny<ArgumentException>(() => Product.Create("پسته", "پستهٔ فله‌ای", 800000m, defaultWeight, step));
    }

    [Fact]
    public void Create_validator_accepts_75_gram_default_and_500_gram_step()
    {
        var request = new CreateProductRequest("پسته", "پستهٔ فله‌ای", Guid.NewGuid(), "Gram", 800000m, 75, 500);

        Assert.True(new CreateProductValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData(75.5, 500)]
    [InlineData(75, 0)]
    public void Create_validator_rejects_invalid_gram_values(decimal defaultWeight, decimal step)
    {
        var request = new CreateProductRequest("پسته", "پستهٔ فله‌ای", Guid.NewGuid(), "Gram", 800000m, defaultWeight, step);

        Assert.False(new CreateProductValidator().Validate(request).IsValid);
    }

    [Fact]
    public void Non_weight_products_do_not_require_weight_policy_fields()
    {
        var request = new CreateProductRequest("سیب", "سیب", Guid.NewGuid(), "Piece", 50000m, 0, 0);

        Assert.True(new CreateProductValidator().Validate(request).IsValid);
    }

    [Fact]
    public void Weight_policy_update_validator_accepts_75_and_500_grams()
    {
        Assert.True(new ChangeWeightQuantityPolicyValidator().Validate(new ChangeWeightQuantityPolicyRequest(75, 500)).IsValid);
    }

    [Fact]
    public void Weight_policy_update_validator_rejects_a_step_that_exceeds_maximum_weight()
    {
        Assert.False(new ChangeWeightQuantityPolicyValidator().Validate(new ChangeWeightQuantityPolicyRequest(99750, 500)).IsValid);
    }

    [Fact]
    public void Quantity_pricing_rejects_duplicate_or_below_minimum_discount_tiers()
    {
        var duplicate = new[] { QuantityDiscountTier.Create(10, 5), QuantityDiscountTier.Create(10, 10) };
        var belowMinimum = new[] { QuantityDiscountTier.Create(5, 5) };

        Assert.Throws<ArgumentException>(() => QuantityPricingPolicy.ByUnit(
            OnlineShop.Services.Catalog.Domain.Products.Enumerations.SalesUnit.Piece, 100, 10, 1, duplicate));
        Assert.Throws<ArgumentException>(() => QuantityPricingPolicy.ByUnit(
            OnlineShop.Services.Catalog.Domain.Products.Enumerations.SalesUnit.Piece, 100, 10, 1, belowMinimum));
    }

    [Fact]
    public void Quantity_pricing_rejects_lower_discount_at_higher_quantity()
    {
        var tiers = new[] { QuantityDiscountTier.Create(10, 10), QuantityDiscountTier.Create(20, 5) };

        Assert.Throws<ArgumentException>(() => QuantityPricingPolicy.ByUnit(
            OnlineShop.Services.Catalog.Domain.Products.Enumerations.SalesUnit.Piece, 100, 1, 1, tiers));
    }

    [Fact]
    public void Product_cannot_be_published_without_a_default_image()
    {
        var product = Product.CreateByPiece("Product", "Description", 100m, categoryId: CategoryId.New());

        Assert.Throws<InvalidOperationException>(() => product.Publish());
    }

    [Fact]
    public void Product_can_be_published_when_basic_catalog_requirements_are_met()
    {
        var product = Product.CreateByPiece("Product", "Description", 100m, categoryId: CategoryId.New());
        product.AddImage("https://example.test/product.jpg", "Product image", true);

        product.Publish();

        Assert.Equal("Published", product.Status.Name);
    }
}
