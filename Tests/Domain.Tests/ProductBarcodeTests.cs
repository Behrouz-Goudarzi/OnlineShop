using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class ProductBarcodeTests
{
    [Theory]
    [InlineData("55123457", "Ean8")]
    [InlineData("4006381333931", "Ean13")]
    public void Create_AcceptsValidEanChecksums(string code, string formatName)
    {
        var format = Enum.Parse<ProductBarcodeFormat>(formatName);
        var barcode = ProductBarcode.Create(ProductId.New(), code, format);
        Assert.Equal(code, barcode.Code);
    }

    [Fact]
    public void Create_RejectsInvalidEanAndMalformedCode128()
    {
        Assert.Throws<ArgumentException>(() => ProductBarcode.Create(ProductId.New(), "55123456", ProductBarcodeFormat.Ean8));
        Assert.Throws<ArgumentException>(() => ProductBarcode.Create(ProductId.New(), "SKU\n1", ProductBarcodeFormat.Code128));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProductBarcode.Create(ProductId.New(), "SKU-1", (ProductBarcodeFormat)99));
    }

    [Fact]
    public void Product_RejectsDuplicateBarcodeAndCanRemoveIt()
    {
        var product = Product.CreateByPiece("چای", "توضیح", 10_000m);
        var barcode = ProductBarcode.Create(product.Id, "55123457", ProductBarcodeFormat.Ean8);
        var id = product.AddBarcode(barcode);

        Assert.Equal(id, Assert.Single(product.Barcodes).Id);
        Assert.Throws<InvalidOperationException>(() => product.AddBarcode(
            ProductBarcode.Create(product.Id, "55123457", ProductBarcodeFormat.Ean8)));
        product.RemoveBarcode(id);
        Assert.Empty(product.Barcodes);
    }

    [Fact]
    public void CatalogModel_MapsBarcodesWithGlobalUniqueCodesAndProductOwnership()
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=CatalogModelTest;Trusted_Connection=True")
            .Options;
        using var db = new CatalogDbContext(options);

        var entity = db.Model.FindEntityType(typeof(ProductBarcode));
        Assert.NotNull(entity);
        Assert.Equal("ProductBarcodes", entity!.GetTableName());
        Assert.Contains(entity.GetIndexes(), index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(ProductBarcode.Code)));
        Assert.Contains(entity.GetForeignKeys(), foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Product));
    }
}
