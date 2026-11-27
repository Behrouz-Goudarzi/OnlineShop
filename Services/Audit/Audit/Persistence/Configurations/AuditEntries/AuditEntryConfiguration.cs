using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Audit.Domain;

namespace OnlineShop.Services.Audit.Persistence.Configurations.AuditEntries;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();

        builder.Property(entry => entry.OccurredAt).IsRequired();
        builder.Property(entry => entry.ActorId).HasMaxLength(64);
        builder.Property(entry => entry.ActorName).HasMaxLength(128);
        builder.Property(entry => entry.Action).HasMaxLength(256).IsRequired();
        builder.Property(entry => entry.EntityType).HasMaxLength(64).IsRequired();
        builder.Property(entry => entry.EntityId).HasMaxLength(128);
        builder.Property(entry => entry.Before).HasMaxLength(4000);
        builder.Property(entry => entry.After).HasMaxLength(4000);
        builder.Property(entry => entry.IpAddress).HasMaxLength(64);
        builder.Property(entry => entry.StatusCode).IsRequired();

        // The admin screen always filters by time and optionally by entity, so both are indexed.
        builder.HasIndex(entry => entry.OccurredAt);
        builder.HasIndex(entry => new { entry.EntityType, entry.EntityId });
        builder.HasIndex(entry => entry.ActorId);
    }
}
