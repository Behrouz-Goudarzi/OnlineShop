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

    [Theory]
    [InlineData("212345000750")]
    [InlineData("21234500075090")]
    [InlineData("21234500075A9")]
    [InlineData("3123450007508")]
    public void Parse_RejectsMalformedOrUnconfiguredBarcodeWithFormatException(string barcode)
    {
        Assert.Throws<FormatException>(() => _parser.Parse(barcode, 160_000m));
    }

    [Fact]
    public void Parse_UsesCallerProvidedBarcodeLayout()
    {
        var parser = new WeightedEan13Parser("21", 4, 6);

        // 21 | 5432 | 001250 | 7: 1,250 grams priced at 200,000 per kilogram.
        var parsed = parser.Parse("2154320012507", 200_000m);

        Assert.Equal("5432", parsed.Plu);
        Assert.Equal(1_250m, parsed.Weight.Grams);
        Assert.Equal(250_000m, parsed.TotalPrice);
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
