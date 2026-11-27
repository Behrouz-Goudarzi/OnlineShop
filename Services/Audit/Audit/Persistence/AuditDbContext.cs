using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Audit.Domain;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Audit.Persistence;

internal sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : EfDbContext(options), IAuditDbContext
{
    internal DbSet<AuditEntry> Entries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditDbContext).Assembly);
}
