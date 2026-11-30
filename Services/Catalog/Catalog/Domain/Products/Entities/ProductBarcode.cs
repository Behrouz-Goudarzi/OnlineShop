using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.Entities;

internal sealed class ProductBarcode : Entity<Guid>
{
    private ProductBarcode(Guid id, ProductId productId, string code, ProductBarcodeFormat format) : base(id)
    {
        if (productId.IsEmpty) throw new ArgumentException("A product is required.", nameof(productId));
        if (!Enum.IsDefined(format)) throw new ArgumentOutOfRangeException(nameof(format));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("A barcode is required.", nameof(code));
        ProductId = productId;
        Format = format;
        Code = Normalize(code, format);
        if (format == ProductBarcodeFormat.Ean8 && !Ean13Checksum.IsValidEan8(Code)) throw new ArgumentException("EAN-8 check digit is invalid.", nameof(code));
        if (format == ProductBarcodeFormat.Ean13 && !Ean13Checksum.IsValidEan13(Code)) throw new ArgumentException("EAN-13 check digit is invalid.", nameof(code));
    }

    private ProductBarcode() : base(Guid.Empty) { Code = string.Empty; }

    public ProductId ProductId { get; private set; }
    public string Code { get; private set; }
    public ProductBarcodeFormat Format { get; private set; }

    public static ProductBarcode Create(ProductId productId, string code, ProductBarcodeFormat format) =>
        new(Guid.NewGuid(), productId, code, format);

    private static string Normalize(string code, ProductBarcodeFormat format)
    {
        var normalized = code.Trim();
        if (format is ProductBarcodeFormat.Ean8 or ProductBarcodeFormat.Ean13)
        {
            if (normalized.Any(character => !char.IsAsciiDigit(character))) throw new ArgumentException("EAN barcode must contain digits only.", nameof(code));
            return normalized;
        }
        if (normalized.Length > 80 || normalized.Any(character => character is < '!' or > '~'))
            throw new ArgumentException("Code 128 data must be 1–80 printable ASCII characters.", nameof(code));
        return normalized;
    }
}

internal enum ProductBarcodeFormat { Ean8 = 1, Ean13 = 2, Code128 = 3 }
