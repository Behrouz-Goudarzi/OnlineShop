using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Journals.Entities;

namespace OnlineShop.Services.Accounting.Persistence;

public sealed class AccountingDbContext(DbContextOptions<AccountingDbContext> options) : EfDbContext(options), IAccountingDbContext
{
    internal DbSet<Account> Accounts => Set<Account>();
    internal DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    internal DbSet<JournalLine> JournalLines => Set<JournalLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountingDbContext).Assembly);
}
