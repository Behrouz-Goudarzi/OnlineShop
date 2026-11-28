using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using System.Text.Json;

namespace OnlineShop.Services.Returns.Persistence.Configurations;

internal sealed class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<ReturnRequest> builder)
    {
        builder.ToTable("ReturnRequests");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id)
            .HasConversion(id => id.Value, value => new Domain.ReturnRequests.StronglyTypeds.ReturnRequestId(value))
            .ValueGeneratedNever();

        builder.Property(request => request.OrderId).IsRequired();
        builder.Property(request => request.Reason).HasConversion<int>().IsRequired();
        builder.Property(request => request.ReasonNote).HasMaxLength(1000).IsRequired();
        builder.Property(request => request.Destination).HasConversion<int>().IsRequired();
        builder.Property(request => request.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(request => request.Status).HasConversion<int>().IsRequired();
        builder.Property(request => request.DecisionNote).HasMaxLength(1000);
        builder.Property(request => request.InspectionNote).HasMaxLength(1000);
        builder.Property(request => request.RefundReference).HasMaxLength(128);
        builder.Property(request => request.RefundAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(request => request.ShippingRefund).HasPrecision(18, 2).IsRequired();
        builder.Property(request => request.ShippingFee).HasPrecision(18, 2).IsRequired();
        builder.Property(request => request.RowVersion).IsRowVersion();

        builder.HasMany(request => request.Lines).WithOne().HasForeignKey("ReturnRequestId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(request => request.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Photos are a short list of URLs. They are stored as a JSON array in one column: a child
        // table would add a join and a key for a handful of strings that are only ever read whole.
        builder.Property<List<string>>("_photoUrls")
            .HasColumnName("PhotoUrls")
            .HasMaxLength(4000)
            .HasConversion(
                urls => JsonSerializer.Serialize(urls, JsonOptions),
                json => (JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? new List<string>()))
            .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (left, right) => left != null && right != null && left.SequenceEqual(right),
                urls => urls.Aggregate(0, (hash, url) => HashCode.Combine(hash, url.GetHashCode(StringComparison.Ordinal))),
                urls => urls.ToList()));

        // The admin queue reads by status and age; a customer reads their own history.
        builder.HasIndex(request => new { request.Status, request.RequestedAt });
        builder.HasIndex(request => new { request.CustomerId, request.RequestedAt });
        builder.HasIndex(request => request.OrderId);
    }
}

internal sealed class ReturnLineConfiguration : IEntityTypeConfiguration<ReturnLine>
{
    public void Configure(EntityTypeBuilder<ReturnLine> builder)
    {
        builder.ToTable("ReturnLines");
        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id)
            .HasConversion(id => id.Value, value => new Domain.ReturnRequests.StronglyTypeds.ReturnLineId(value))
            .ValueGeneratedNever();

        builder.Property(line => line.ProductId).IsRequired();
        builder.Property(line => line.ProductName).HasMaxLength(300).IsRequired();
        builder.Property(line => line.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(line => line.BoughtQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(line => line.PaidLineTotal).HasPrecision(18, 2).IsRequired();
        builder.HasIndex(line => new { line.ProductId });
    }
}
