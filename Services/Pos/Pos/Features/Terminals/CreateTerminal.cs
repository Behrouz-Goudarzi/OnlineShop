using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Domain;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Terminals;

internal static class CreateTerminal
{
    internal sealed record Request(string Code, string Name);
    public static void Map(IEndpointRouteBuilder endpoints) => endpoints.MapPost("", HandleAsync).WithName("CreatePosTerminal");

    private static async Task<IResult> HandleAsync(Request request, PosDbContext db, CancellationToken cancellationToken)
    {
        Terminal terminal;
        try { terminal = Terminal.Create(request.Code, request.Name); }
        catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["terminal"] = [exception.Message] }); }
        if (await db.Terminals.AnyAsync(x => x.Code == terminal.Code, cancellationToken))
            return Results.Conflict(new { message = "کد صندوق تکراری است." });
        db.Add(terminal);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) { return Results.Conflict(new { message = "کد صندوق تکراری است." }); }
        return Results.Created($"/api/pos/terminals/{terminal.Id}", new TerminalResponse(terminal.Id, terminal.Code, terminal.Name, terminal.IsActive));
    }
}

internal sealed record TerminalResponse(Guid Id, string Code, string Name, bool IsActive);
