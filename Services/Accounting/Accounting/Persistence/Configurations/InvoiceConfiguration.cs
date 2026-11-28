using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Accounting.Domain.Invoices;
using OnlineShop.Services.Accounting.Domain.Invoices.Entities;
using OnlineShop.Services.Accounting.Domain.Periods;
using OnlineShop.Services.Accounting.Domain.Postings;
using OnlineShop.Services.Accounting.Domain.Sequences;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices", "Accounting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new InvoiceId(x)).ValueGeneratedNever();
        builder.Property(x => x.Number).HasMaxLength(32).IsRequired();
        builder.Property(x => x.FiscalYear).IsRequired();
        builder.Property(x => x.Kind).HasConversion<int>().IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.CustomerId);
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Subtotal).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Discount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Shipping).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Tax).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Total).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.IssuedAt).IsRequired();
        builder.Property(x => x.CreditNoteForId);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("InvoiceId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        // One invoice per order: the unique index is what makes issuing idempotent even under a race.
        builder.HasIndex(x => x.OrderId).IsUnique().HasFilter("[Kind] = 1");
        builder.HasIndex(x => new { x.FiscalYear, x.Number }).IsUnique();
        builder.HasIndex(x => new { x.CustomerId, x.IssuedAt });
    }
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines", "Accounting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new InvoiceLineId(x)).ValueGeneratedNever();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.LineDiscount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.TaxRate).HasPrecision(9, 6).IsRequired();
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.LineTotal).HasPrecision(18, 2).IsRequired();
        builder.Property<InvoiceId>("InvoiceId").HasConversion(x => x.Value, x => new InvoiceId(x)).IsRequired();
        builder.HasIndex("InvoiceId");
    }
}

internal sealed class FiscalPeriodConfiguration : IEntityTypeConfiguration<FiscalPeriod>
{
    public void Configure(EntityTypeBuilder<FiscalPeriod> builder)
    {
        builder.ToTable("FiscalPeriods", "Accounting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new FiscalPeriodId(x)).ValueGeneratedNever();
        builder.Property(x => x.Year).IsRequired();
        builder.Property(x => x.Start).IsRequired();
        builder.Property(x => x.End).IsRequired();
        builder.Property(x => x.IsClosed).IsRequired();
        builder.Property(x => x.ClosedAt);
        builder.HasIndex(x => x.Year).IsUnique();
    }
}

internal sealed class InvoiceSequenceConfiguration : IEntityTypeConfiguration<InvoiceSequence>
{
    public void Configure(EntityTypeBuilder<InvoiceSequence> builder)
    {
        builder.ToTable("InvoiceSequences", "Accounting");
        builder.HasKey(x => x.FiscalYear);
        builder.Property(x => x.FiscalYear).ValueGeneratedNever();
        builder.Property(x => x.LastNumber).IsRequired();
    }
}

internal sealed class PostingFailureConfiguration : IEntityTypeConfiguration<PostingFailure>
{
    public void Configure(EntityTypeBuilder<PostingFailure> builder)
    {
        builder.ToTable("PostingFailures", "Accounting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new PostingFailureId(x)).ValueGeneratedNever();
        builder.Property(x => x.InvoiceId).IsRequired();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.ResolvedAt);
        builder.HasIndex(x => x.InvoiceId);
        builder.HasIndex(x => x.ResolvedAt);
    }
}

internal sealed class JournalSequenceConfiguration : IEntityTypeConfiguration<JournalSequence>
{
    public void Configure(EntityTypeBuilder<JournalSequence> builder)
    {
        builder.ToTable("JournalSequences", "Accounting");
        builder.HasKey(x => x.FiscalYear);
        builder.Property(x => x.FiscalYear).ValueGeneratedNever();
        builder.Property(x => x.LastNumber).IsRequired();
    }
}