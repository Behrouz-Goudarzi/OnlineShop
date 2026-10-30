using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;
using OnlineShop.Services.Catalog.Features.Products.Commands.ChangeWeightQuantityPolicy;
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
}
