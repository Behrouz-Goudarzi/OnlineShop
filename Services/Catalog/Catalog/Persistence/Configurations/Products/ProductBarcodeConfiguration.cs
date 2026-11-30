using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Persistence.Configurations.Products;

internal sealed class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> builder)
    {
        builder.ToTable("ProductBarcodes", "Catalog");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProductId)
            .HasConversion(id => id.Value, value => new ProductId(value))
            .IsRequired();
        builder.Property(x => x.Code).HasMaxLength(80).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(x => x.Format).HasConversion<int>().IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.ProductId);
    }
}
