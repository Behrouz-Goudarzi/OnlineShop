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
        modelBuilder.HasAnnotation("ProductVersion", "10.0.13").HasAnnotation("Relational:MaxIdentifierLength", 128);

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.CashierShift", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<string>("CashierId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            entity.Property<decimal?>("CashDifference").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<DateTimeOffset?>("ClosedAt").HasColumnType("datetimeoffset");
            entity.Property<decimal?>("ClosingCash").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<decimal>("ExpectedCash").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<DateTimeOffset>("OpenedAt").HasColumnType("datetimeoffset");
            entity.Property<decimal>("OpeningCash").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<Guid>("TerminalId").HasColumnType("uniqueidentifier");
            entity.Property<byte[]>("Version").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().IsRequired().HasColumnType("rowversion");
            entity.HasKey("Id");
            entity.HasIndex("TerminalId");
            entity.HasIndex("TerminalId", "ClosedAt");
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

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosReceiptSequence", entity =>
        {
            entity.Property<Guid>("TerminalId").HasColumnType("uniqueidentifier");
            entity.Property<long>("NextNumber").HasColumnType("bigint");
            entity.HasKey("TerminalId");
            entity.ToTable("PosReceiptSequences");
        });

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosHeldBasket", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<string>("CashierId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            entity.Property<DateTimeOffset>("HeldAt").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("ResumedAt").HasColumnType("datetimeoffset");
            entity.Property<Guid>("ShiftId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("TerminalId").HasColumnType("uniqueidentifier");
            entity.Property<byte[]>("Version").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().IsRequired().HasColumnType("rowversion");
            entity.HasKey("Id");
            entity.HasIndex("TerminalId");
            entity.HasIndex("ShiftId", "ResumedAt");
            entity.ToTable("PosHeldBaskets");
        });

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosHeldBasketLine", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<string>("Barcode").IsRequired().HasMaxLength(80).HasColumnType("nvarchar(80)");
            entity.Property<Guid>("HeldBasketId").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("MinimumQuantity").HasPrecision(18, 4).HasColumnType("decimal(18,4)");
            entity.Property<string>("Name").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.Property<decimal>("OrderIncrement").HasPrecision(18, 4).HasColumnType("decimal(18,4)");
            entity.Property<decimal>("PricePerUnit").HasPrecision(18, 4).HasColumnType("decimal(18,4)");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("Quantity").HasPrecision(18, 4).HasColumnType("decimal(18,4)");
            entity.Property<string>("SalesUnit").IsRequired().HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.Property<string>("Sku").HasMaxLength(64).HasColumnType("nvarchar(64)");
            entity.HasKey("Id");
            entity.HasIndex("HeldBasketId");
            entity.ToTable("PosHeldBasketLines");
        });

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosSale", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<string>("CashierId").IsRequired().HasMaxLength(450).HasColumnType("nvarchar(450)");
            entity.Property<DateTimeOffset>("CreatedAt").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("VoidedAt").HasColumnType("datetimeoffset");
            entity.Property<string>("VoidedBy").HasMaxLength(450).HasColumnType("nvarchar(450)");
            entity.Property<string>("VoidReason").HasMaxLength(500).HasColumnType("nvarchar(500)");
            entity.Property<string>("IdempotencyKey").IsRequired().HasMaxLength(128).UseCollation("Latin1_General_100_BIN2").HasColumnType("nvarchar(128)");
            entity.Property<long>("ReceiptNumber").HasColumnType("bigint");
            entity.Property<string>("RequestFingerprint").IsRequired().HasMaxLength(64).HasColumnType("nvarchar(64)");
            entity.Property<Guid>("ShiftId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("TerminalId").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("Total").HasPrecision(18, 0).HasColumnType("decimal(18,0)");
            entity.HasKey("Id");
            entity.HasIndex("IdempotencyKey").IsUnique();
            entity.HasIndex("ShiftId");
            entity.HasIndex("TerminalId", "ReceiptNumber").IsUnique();
            entity.ToTable("PosSales");
        });

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosSaleLine", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("LineTotal").HasPrecision(18, 0).HasColumnType("decimal(18,0)");
            entity.Property<string>("Name").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("PosSaleId").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("Quantity").HasPrecision(18, 4).HasColumnType("decimal(18,4)");
            entity.Property<decimal>("UnitPrice").HasPrecision(18, 4).HasColumnType("decimal(18,4)");
            entity.HasKey("Id");
            entity.HasIndex("PosSaleId");
            entity.ToTable("PosSaleLines");
        });

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosPayment", entity =>
        {
            entity.Property<Guid>("Id").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("Amount").HasPrecision(18, 0).HasColumnType("decimal(18,0)");
            entity.Property<int>("Method").HasColumnType("int");
            entity.Property<Guid>("PosSaleId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("PosSaleId");
            entity.ToTable("PosPayments");
        });

        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosSaleLine", entity =>
            entity.HasOne("OnlineShop.Services.Pos.Domain.PosSale", null).WithMany("Lines")
                .HasForeignKey("PosSaleId").OnDelete(DeleteBehavior.Cascade).IsRequired());
        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosPayment", entity =>
            entity.HasOne("OnlineShop.Services.Pos.Domain.PosSale", null).WithMany("Payments")
                .HasForeignKey("PosSaleId").OnDelete(DeleteBehavior.Cascade).IsRequired());
        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosSale", entity =>
        {
            entity.HasOne("OnlineShop.Services.Pos.Domain.CashierShift", null).WithMany()
                .HasForeignKey("ShiftId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("OnlineShop.Services.Pos.Domain.Terminal", null).WithMany()
                .HasForeignKey("TerminalId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.Navigation("Lines");
            entity.Navigation("Payments");
        });
        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosHeldBasketLine", entity =>
            entity.HasOne("OnlineShop.Services.Pos.Domain.PosHeldBasket", null).WithMany("Lines")
                .HasForeignKey("HeldBasketId").OnDelete(DeleteBehavior.Cascade).IsRequired());
        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosHeldBasket", entity =>
        {
            entity.HasOne("OnlineShop.Services.Pos.Domain.CashierShift", null).WithMany()
                .HasForeignKey("ShiftId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("OnlineShop.Services.Pos.Domain.Terminal", null).WithMany()
                .HasForeignKey("TerminalId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.Navigation("Lines");
        });
        modelBuilder.Entity("OnlineShop.Services.Pos.Domain.PosReceiptSequence", entity =>
            entity.HasOne("OnlineShop.Services.Pos.Domain.Terminal", null).WithMany()
                .HasForeignKey("TerminalId").OnDelete(DeleteBehavior.Cascade).IsRequired());
    }
}
