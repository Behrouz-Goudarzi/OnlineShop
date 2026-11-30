using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class WeightedEan13ParserTests
{
    private readonly WeightedEan13Parser _parser = new("2", 5, 6);

    [Fact]
    public void Parse_ReturnsPluWeightInGramsAndDecimalPrice()
    {
        // EAN-13 check digit for 2 | 12345 | 000750 is 9.
        var parsed = _parser.Parse("2123450007509", 160_000m);

        Assert.Equal("12345", parsed.Plu);
        Assert.Equal(750m, parsed.Weight.Grams);
        Assert.Equal(120_000m, parsed.TotalPrice);
    }

    [Fact]
    public void Parse_RejectsBadCheckDigitAndZeroWeight()
    {
        Assert.Throws<FormatException>(() => _parser.Parse("2123450007500", 160_000m));
        Assert.Throws<FormatException>(() => _parser.Parse("2123450000005", 160_000m));
    }

    [Fact]
    public void Constructor_RequiresTheConfiguredFieldsToFillThePayload()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WeightedEan13Parser("2", 5, 5));
    }

    [Fact]
    public void Checksum_ValidatesEan8AndEan13()
    {
        Assert.True(Ean13Checksum.IsValidEan13("4006381333931"));
        Assert.True(Ean13Checksum.IsValidEan8("55123457"));
        Assert.False(Ean13Checksum.IsValidEan8("55123456"));
    }
}
