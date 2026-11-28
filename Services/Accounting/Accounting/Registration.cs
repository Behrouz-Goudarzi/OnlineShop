using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using FluentValidation;
using OnlineShop.Services.Accounting.Features.Accounts.Commands.CreateAccount;
using OnlineShop.Services.Accounting.Features.Accounts.Queries.GetAccounts;
using OnlineShop.Services.Accounting.Features.Invoices;
using OnlineShop.Services.Accounting.Features.Journals.Commands.CreateJournalEntry;
using OnlineShop.Services.Accounting.Features.Journals.Queries.GetTrialBalance;
using OnlineShop.Services.Accounting.Features.Periods;
using OnlineShop.Services.Accounting.Features.Postings;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Accounting;

public static class Registration
{
    public static IServiceCollection AddAccountingPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configureOptions)
    {
        services.AddDbContext<AccountingDbContext>(configureOptions);
        services.AddScoped<IAccountingDbContext>(provider => provider.GetRequiredService<AccountingDbContext>());
        return services;
    }

    public static IServiceCollection AddAccountingFeatures(this IServiceCollection services, IConfiguration? configuration = null)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        // §7: posting account codes and the PDF budget are knobs, not constants.
        services.Configure<AccountingOptions>(options =>
        {
            var section = configuration?.GetSection(AccountingOptions.SectionName);
            if (section is null) return;
            if (!string.IsNullOrWhiteSpace(section[nameof(AccountingOptions.ReceivableAccountCode)]))
                options.ReceivableAccountCode = section[nameof(AccountingOptions.ReceivableAccountCode)]!;
            if (!string.IsNullOrWhiteSpace(section[nameof(AccountingOptions.SalesAccountCode)]))
                options.SalesAccountCode = section[nameof(AccountingOptions.SalesAccountCode)]!;
            if (!string.IsNullOrWhiteSpace(section[nameof(AccountingOptions.TaxPayableAccountCode)]))
                options.TaxPayableAccountCode = section[nameof(AccountingOptions.TaxPayableAccountCode)]!;
            if (int.TryParse(section[nameof(AccountingOptions.PdfPerMinute)], out var pdf)) options.PdfPerMinute = pdf;
        });
        services.AddScoped<SalesInvoiceService>();
        services.AddScoped<ISalesInvoiceService>(provider => provider.GetRequiredService<SalesInvoiceService>());
        return services;
    }

    public static IEndpointRouteBuilder MapAccountingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("").RequireAuthorization("BackOffice");
        admin.MapCreateAccountEndpoint();
        admin.MapGetAccountsEndpoint();
        admin.MapCreateJournalEntryEndpoint();
        admin.MapGetTrialBalanceEndpoint();
        admin.MapPeriodEndpoints();
        admin.MapReconciliationEndpoints();
        // Invoices are read by their owner or back office, so they are mapped outside the admin group.
        endpoints.MapInvoiceEndpoints();
        return endpoints;
    }
}
