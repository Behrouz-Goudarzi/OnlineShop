using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Cart.Domain.Carts.Entities;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;

namespace OnlineShop.Services.Cart.Persistence.Configurations;

internal sealed class CartAddOperationConfiguration : IEntityTypeConfiguration<CartAddOperation>
{
    public void Configure(EntityTypeBuilder<CartAddOperation> builder)
    {
        builder.ToTable("CartAddOperations", "Cart");
        builder.HasKey(operation => new { operation.CartId, operation.Id });
        builder.Property(operation => operation.Id).ValueGeneratedNever();
        builder.Property(operation => operation.CartId)
            .HasConversion(value => value.Value, value => CartId.From(value))
            .IsRequired();
        builder.Property(operation => operation.ProductId)
            .HasConversion(value => value.Value, value => CatalogProductId.From(value))
            .IsRequired();
        builder.Property(operation => operation.Quantity).IsRequired();
    }
}
