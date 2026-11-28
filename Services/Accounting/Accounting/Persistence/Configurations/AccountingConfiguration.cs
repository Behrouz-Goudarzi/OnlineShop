using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Journals.Entities;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts", "Accounting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new AccountId(x)).ValueGeneratedNever();
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Type).HasConversion<int>().IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.ParentId).HasConversion(x => x!.Value.Value, x => new AccountId(x));
        builder.HasIndex(x => x.ParentId);
    }
}

internal sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("JournalEntries", "Accounting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new JournalEntryId(x)).ValueGeneratedNever();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        // D-18: an entry records what produced it, what it corrects, and its gap-free number.
        builder.Property(x => x.Source).HasMaxLength(32).IsRequired();
        builder.Property(x => x.SourceId);
        builder.Property(x => x.ReversalOfId);
        builder.Property(x => x.Number);
        builder.HasIndex(x => new { x.Source, x.SourceId });
        builder.HasIndex(x => x.ReversalOfId);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("JournalEntryId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.ToTable("JournalLines", "Accounting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new JournalLineId(x)).ValueGeneratedNever();
        builder.Property(x => x.AccountId).HasConversion(x => x.Value, x => new AccountId(x)).IsRequired();
        builder.Property(x => x.Debit).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Credit).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300);
        builder.Property(x => x.JournalEntryId).HasConversion(x => x.Value, x => new JournalEntryId(x)).IsRequired();
        builder.HasIndex("JournalEntryId", nameof(JournalLine.AccountId));
    }
}
