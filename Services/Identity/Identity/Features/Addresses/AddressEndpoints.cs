using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Identity.Domain.Addresses;
using OnlineShop.Services.Identity.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Identity.Features.Addresses;

internal sealed record AddressRequest(string ReceiverName, string Phone, string Province, string City,
    string PostalCode, string Line1, string? Note = null, bool IsDefault = false);

/// <summary>
/// §8 address book. Every route is scoped to the signed-in customer: the owner is read from the token
/// and never from the body, so one customer cannot reach another's address (IDOR, mass assignment).
/// </summary>
internal static class AddressEndpoints
{
    internal static IEndpointRouteBuilder MapAddressEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/addresses").RequireAuthorization("Customer");
        group.MapGet("", ListAsync).WithName("ListAddresses");
        group.MapPost("", CreateAsync).WithName("CreateAddress");
        group.MapPut("/{addressId:guid}", UpdateAsync).WithName("UpdateAddress");
        group.MapDelete("/{addressId:guid}", DeleteAsync).WithName("DeleteAddress");
        group.MapPost("/{addressId:guid}/default", MakeDefaultAsync).WithName("MakeAddressDefault");
        return endpoints;
    }

    private static async Task<IResult> ListAsync(IdentityDbContext db, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        var rows = await db.Set<CustomerAddress>().AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.IsDefault)
            .ThenBy(item => item.City)
            .Select(item => ToRow(item))
            .ToListAsync(cancellationToken);
        return Results.Ok(rows);
    }

    private static async Task<IResult> CreateAsync(AddressRequest request, IdentityDbContext db,
        ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();

        CustomerAddress address;
        try
        {
            address = CustomerAddress.Create(userId.Value, request.ReceiverName, request.Phone, request.Province,
                request.City, request.PostalCode, request.Line1, request.Note);
        }
        catch (DomainException exception)
        {
            return Problem(exception);
        }

        var existing = await db.Set<CustomerAddress>()
            .Where(item => item.UserId == userId)
            .ToListAsync(cancellationToken);

        // The first address is always the default; asking for a new default clears the old one.
        if (request.IsDefault || existing.Count == 0)
        {
            foreach (var item in existing) item.ClearDefault();
            address.MarkDefault();
        }

        db.Set<CustomerAddress>().Add(address);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/addresses/{address.Id}", ToRow(address));
    }

    private static async Task<IResult> UpdateAsync(Guid addressId, AddressRequest request, IdentityDbContext db,
        ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        var address = await LoadAsync(db, addressId, userId.Value, cancellationToken);
        if (address is null) return Results.NotFound();

        try
        {
            address.Update(request.ReceiverName, request.Phone, request.Province, request.City, request.PostalCode,
                request.Line1, request.Note);
        }
        catch (DomainException exception)
        {
            return Problem(exception);
        }

        if (request.IsDefault) await PromoteAsync(db, address, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToRow(address));
    }

    private static async Task<IResult> MakeDefaultAsync(Guid addressId, IdentityDbContext db,
        ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        var address = await LoadAsync(db, addressId, userId.Value, cancellationToken);
        if (address is null) return Results.NotFound();

        await PromoteAsync(db, address, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToRow(address));
    }

    private static async Task<IResult> DeleteAsync(Guid addressId, IdentityDbContext db, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        var address = await LoadAsync(db, addressId, userId.Value, cancellationToken);
        if (address is null) return Results.NotFound();

        var wasDefault = address.IsDefault;
        db.Set<CustomerAddress>().Remove(address);
        await db.SaveChangesAsync(cancellationToken);

        // Deleting the default promotes the next address, so checkout never starts without one.
        if (wasDefault)
        {
            var next = await db.Set<CustomerAddress>()
                .Where(item => item.UserId == userId)
                .OrderBy(item => item.City)
                .FirstOrDefaultAsync(cancellationToken);
            if (next is not null)
            {
                next.MarkDefault();
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return Results.NoContent();
    }

    private static async Task PromoteAsync(IdentityDbContext db, CustomerAddress address,
        CancellationToken cancellationToken)
    {
        var others = await db.Set<CustomerAddress>()
            .Where(item => item.UserId == address.UserId && item.Id != address.Id)
            .ToListAsync(cancellationToken);
        foreach (var item in others) item.ClearDefault();
        address.MarkDefault();
    }

    private static Task<CustomerAddress?> LoadAsync(IdentityDbContext db, Guid addressId, Guid userId,
        CancellationToken cancellationToken) =>
        db.Set<CustomerAddress>()
            .FirstOrDefaultAsync(item => item.Id == addressId && item.UserId == userId, cancellationToken);

    private static AddressRow ToRow(CustomerAddress address) =>
        new(address.Id, address.ReceiverName, address.Phone, address.Province, address.City, address.PostalCode,
            address.Line1, address.Note, address.IsDefault);

    private static Guid? UserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static IResult Problem(DomainException exception) =>
        Results.Problem(exception.Message, statusCode: exception.StatusCode,
            extensions: new Dictionary<string, object?> { ["code"] = exception.Code });
}

internal sealed record AddressRow(Guid Id, string ReceiverName, string Phone, string Province, string City,
    string PostalCode, string Line1, string? Note, bool IsDefault);
