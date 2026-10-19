using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using OnlineShop.Services.Accounting.Features.Accounts.Commands.CreateAccount;
using OnlineShop.Services.Accounting.Features.Accounts.Queries.GetAccounts;
using OnlineShop.Services.Accounting.Features.Journals.Commands.CreateJournalEntry;
using OnlineShop.Services.Accounting.Features.Journals.Queries.GetTrialBalance;

namespace OnlineShop.Services.Accounting;

public static class Registration
{
    public static IServiceCollection AddAccountingPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configureOptions)
    {
        services.AddDbContext<AccountingDbContext>(configureOptions);
        services.AddScoped<IAccountingDbContext>(provider => provider.GetRequiredService<AccountingDbContext>());
        return services;
    }

    public static IServiceCollection AddAccountingFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        return services;
    }

    public static IEndpointRouteBuilder MapAccountingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("").RequireAuthorization("BackOffice");
        admin.MapCreateAccountEndpoint();
        admin.MapGetAccountsEndpoint();
        admin.MapCreateJournalEntryEndpoint();
        admin.MapGetTrialBalanceEndpoint();
        return endpoints;
    }
}
