using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Terminals;

internal static class ListTerminals
{
    public static void Map(IEndpointRouteBuilder endpoints) => endpoints.MapGet("/terminals", HandleAsync).WithName("ListPosTerminals");

    private static async Task<IReadOnlyList<TerminalResponse>> HandleAsync(PosDbContext db, CancellationToken cancellationToken) =>
        await db.Terminals.AsNoTracking().OrderBy(x => x.Code)
            .Select(x => new TerminalResponse(x.Id, x.Code, x.Name, x.IsActive))
            .ToListAsync(cancellationToken);
}
