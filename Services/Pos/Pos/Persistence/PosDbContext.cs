using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Domain;

namespace OnlineShop.Services.Pos.Persistence;

public sealed class PosDbContext(DbContextOptions<PosDbContext> options) : DbContext(options)
{
    internal DbSet<CashierShift> CashierShifts => Set<CashierShift>();
    internal DbSet<Terminal> Terminals => Set<Terminal>();
    internal DbSet<PosSale> PosSales => Set<PosSale>();
    internal DbSet<PosReceiptSequence> ReceiptSequences => Set<PosReceiptSequence>();
    internal DbSet<PosHeldBasket> HeldBaskets => Set<PosHeldBasket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var terminal = modelBuilder.Entity<Terminal>();
        terminal.ToTable("PosTerminals");
        terminal.HasKey(x => x.Id);
        terminal.Property(x => x.Code).HasMaxLength(32).IsRequired();
        terminal.Property(x => x.Name).HasMaxLength(120).IsRequired();
        terminal.HasIndex(x => x.Code).IsUnique();

        var sale = modelBuilder.Entity<PosSale>();
        sale.ToTable("PosSales");
        sale.HasKey(x => x.Id);
        sale.Property(x => x.CashierId).HasMaxLength(450).IsRequired();
        sale.Property(x => x.IdempotencyKey).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2").IsRequired();
        sale.Property(x => x.RequestFingerprint).HasMaxLength(64).IsRequired();
        sale.Property(x => x.Total).HasPrecision(18, 0);
        sale.Property(x => x.VoidedBy).HasMaxLength(450);
        sale.Property(x => x.VoidReason).HasMaxLength(500);
        sale.HasIndex(x => x.IdempotencyKey).IsUnique();
        sale.HasIndex(x => new { x.TerminalId, x.ReceiptNumber }).IsUnique();
        sale.HasOne<CashierShift>().WithMany().HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.Restrict);
        sale.HasOne<Terminal>().WithMany().HasForeignKey(x => x.TerminalId).OnDelete(DeleteBehavior.Restrict);
        sale.HasMany(x => x.Lines).WithOne().HasForeignKey("PosSaleId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        sale.HasMany(x => x.Payments).WithOne().HasForeignKey("PosSaleId").IsRequired().OnDelete(DeleteBehavior.Cascade);

        var line = modelBuilder.Entity<PosSaleLine>();
        line.ToTable("PosSaleLines");
        line.HasKey(x => x.Id);
        line.Property(x => x.Name).HasMaxLength(200).IsRequired();
        line.Property(x => x.UnitPrice).HasPrecision(18, 4);
        line.Property(x => x.Quantity).HasPrecision(18, 4);
        line.Property(x => x.LineTotal).HasPrecision(18, 0);

        var payment = modelBuilder.Entity<PosPayment>();
        payment.ToTable("PosPayments");
        payment.HasKey(x => x.Id);
        payment.Property(x => x.Amount).HasPrecision(18, 0);

        var sequence = modelBuilder.Entity<PosReceiptSequence>();
        sequence.ToTable("PosReceiptSequences");
        sequence.HasKey(x => x.TerminalId);
        sequence.Property(x => x.NextNumber).IsRequired();
        sequence.HasOne<Terminal>().WithMany().HasForeignKey(x => x.TerminalId).OnDelete(DeleteBehavior.Cascade);

        var heldBasket = modelBuilder.Entity<PosHeldBasket>();
        heldBasket.ToTable("PosHeldBaskets");
        heldBasket.HasKey(x => x.Id);
        heldBasket.Property(x => x.CashierId).HasMaxLength(450).IsRequired();
        heldBasket.Property(x => x.Version).IsRowVersion();
        heldBasket.Ignore(x => x.IsHeld);
        heldBasket.HasIndex(x => new { x.ShiftId, x.ResumedAt });
        heldBasket.HasOne<CashierShift>().WithMany().HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.Restrict);
        heldBasket.HasOne<Terminal>().WithMany().HasForeignKey(x => x.TerminalId).OnDelete(DeleteBehavior.Restrict);
        heldBasket.HasMany(x => x.Lines).WithOne().HasForeignKey("HeldBasketId").IsRequired().OnDelete(DeleteBehavior.Cascade);

        var heldLine = modelBuilder.Entity<PosHeldBasketLine>();
        heldLine.ToTable("PosHeldBasketLines");
        heldLine.HasKey(x => x.Id);
        heldLine.Property(x => x.Name).HasMaxLength(200).IsRequired();
        heldLine.Property(x => x.Sku).HasMaxLength(64);
        heldLine.Property(x => x.Barcode).HasMaxLength(80).IsRequired();
        heldLine.Property(x => x.SalesUnit).HasMaxLength(32).IsRequired();
        heldLine.Property(x => x.PricePerUnit).HasPrecision(18, 4);
        heldLine.Property(x => x.MinimumQuantity).HasPrecision(18, 4);
        heldLine.Property(x => x.OrderIncrement).HasPrecision(18, 4);
        heldLine.Property(x => x.Quantity).HasPrecision(18, 4);

        var shift = modelBuilder.Entity<CashierShift>();
        shift.ToTable("CashierShifts");
        shift.HasKey(x => x.Id);
        shift.Property(x => x.CashierId).HasMaxLength(450).IsRequired();
        shift.Property(x => x.OpeningCash).HasPrecision(18, 2);
        shift.Property(x => x.ExpectedCash).HasPrecision(18, 2);
        shift.Property(x => x.ClosingCash).HasPrecision(18, 2);
        shift.Property(x => x.CashDifference).HasPrecision(18, 2);
        shift.Ignore(x => x.IsOpen);
        shift.Property(x => x.Version).IsRowVersion();
        shift.HasIndex(x => new { x.TerminalId, x.ClosedAt });
        shift.HasIndex(x => x.TerminalId).IsUnique().HasFilter("[ClosedAt] IS NULL").HasDatabaseName("IX_CashierShifts_TerminalId_Active");
    }
}
