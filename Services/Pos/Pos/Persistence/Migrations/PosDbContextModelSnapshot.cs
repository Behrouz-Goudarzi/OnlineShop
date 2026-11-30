using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Persistence.Migrations;

[DbContext(typeof(PosDbContext))]
public sealed class PosDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.13")
            .HasAnnotation("Relational:MaxIdentifierLength", 128);

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.CashierShift", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<string>("CashierId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            entity.Property<decimal?>("CashDifference").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<DateTimeOffset?>("ClosedAt").HasColumnType("datetimeoffset");
            entity.Property<decimal?>("ClosingCash").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<DateTimeOffset>("OpenedAt").HasColumnType("datetimeoffset");
            entity.Property<decimal>("OpeningCash").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<Guid>("TerminalId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("TerminalId");
            entity.HasIndex("TerminalId").IsUnique().HasFilter("[ClosedAt] IS NULL").HasDatabaseName("IX_CashierShifts_TerminalId_Active");
            entity.ToTable("CashierShifts");
        });

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.Terminal", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<string>("Code").IsRequired().HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            entity.Property<bool>("IsActive").HasColumnType("bit");
            entity.Property<string>("Name").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            entity.HasKey("Id");
            entity.HasIndex("Code").IsUnique();
            entity.ToTable("PosTerminals");
        });
    }
}
