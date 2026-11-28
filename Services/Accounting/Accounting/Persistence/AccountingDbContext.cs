using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Invoices;
using OnlineShop.Services.Accounting.Domain.Invoices.Entities;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Journals.Entities;
using OnlineShop.Services.Accounting.Domain.Periods;
using OnlineShop.Services.Accounting.Domain.Postings;
using OnlineShop.Services.Accounting.Domain.Sequences;

namespace OnlineShop.Services.Accounting.Persistence;

public sealed class AccountingDbContext(DbContextOptions<AccountingDbContext> options) : EfDbContext(options), IAccountingDbContext
{
    internal DbSet<Account> Accounts => Set<Account>();
    internal DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    internal DbSet<JournalLine> JournalLines => Set<JournalLine>();
    internal DbSet<Invoice> Invoices => Set<Invoice>();
    internal DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    internal DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();
    internal DbSet<InvoiceSequence> InvoiceSequences => Set<InvoiceSequence>();
    internal DbSet<PostingFailure> PostingFailures => Set<PostingFailure>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountingDbContext).Assembly);
}
