using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Identity.Domain.Addresses;

namespace OnlineShop.Services.Identity.Persistence.Configurations;

internal sealed class CustomerAddressConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("CustomerAddresses", "Identity");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.ReceiverName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Province).HasMaxLength(120).IsRequired();
        builder.Property(x => x.City).HasMaxLength(120).IsRequired();
        builder.Property(x => x.PostalCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Line1).HasMaxLength(400).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(400);
        builder.Property(x => x.IsDefault).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.IsDefault });
    }
}
