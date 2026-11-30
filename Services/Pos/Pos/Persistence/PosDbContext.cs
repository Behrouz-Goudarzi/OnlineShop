using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Domain;

namespace OnlineShop.Services.Pos.Persistence;

public sealed class PosDbContext(DbContextOptions<PosDbContext> options) : DbContext(options)
{
    internal DbSet<CashierShift> CashierShifts => Set<CashierShift>();
    internal DbSet<Terminal> Terminals => Set<Terminal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var terminal = modelBuilder.Entity<Terminal>();
        terminal.ToTable("PosTerminals");
        terminal.HasKey(x => x.Id);
        terminal.Property(x => x.Code).HasMaxLength(32).IsRequired();
        terminal.Property(x => x.Name).HasMaxLength(120).IsRequired();
        terminal.HasIndex(x => x.Code).IsUnique();

        var shift = modelBuilder.Entity<CashierShift>();
        shift.ToTable("CashierShifts");
        shift.HasKey(x => x.Id);
        shift.Property(x => x.CashierId).HasMaxLength(450).IsRequired();
        shift.Property(x => x.OpeningCash).HasPrecision(18, 2);
        shift.Property(x => x.ClosingCash).HasPrecision(18, 2);
        shift.Property(x => x.CashDifference).HasPrecision(18, 2);
        shift.Ignore(x => x.IsOpen);
        shift.HasIndex(x => new { x.TerminalId, x.ClosedAt });
        shift.HasIndex(x => x.TerminalId).IsUnique().HasFilter("[ClosedAt] IS NULL").HasDatabaseName("IX_CashierShifts_TerminalId_Active");
    }
}
