using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Accounting.Features.Journals.Commands.CreateJournalEntry;

internal static class CreateJournalEntryEndpoint
{
    internal static IEndpointRouteBuilder MapCreateJournalEntryEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/accounting/journal-entries", CreateJournalEntryHandler.HandleAsync)
            .WithName("CreateAccountingJournalEntry")
            .AddEndpointFilter<ValidationEndpointFilter<CreateJournalEntryRequest>>();
        return endpoints;
    }
}
