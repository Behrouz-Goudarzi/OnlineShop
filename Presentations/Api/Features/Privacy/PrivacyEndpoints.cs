using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Audit.Features.AuditEntries;
using OnlineShop.Services.Identity.Domain;
using OnlineShop.Services.Identity.Domain.Addresses;
using OnlineShop.Services.Identity.Persistence;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.Text;

namespace OnlineShop.Api.Features.Privacy;

/// <summary>
/// §10 privacy, on the data the shop holds about a person. A back-office list shows masked contact
/// details by default; the full value is a separate, deliberate action that writes an audit line, so
/// "who looked at this customer's phone" is answerable. A customer's data can be exported on request
/// and the account can be anonymized without deleting the orders that must stay for the ledger
/// (D-18, D-19).
/// </summary>
internal static class PrivacyEndpoints
{
    internal static IEndpointRouteBuilder MapPrivacyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var read = endpoints.MapGroup("/api/admin/customers").RequireAuthorization("BackOffice");
        read.MapGet("", ListAsync).WithName("ListCustomers");
        read.MapGet("/{userId:guid}", GetMaskedAsync).WithName("GetCustomerMasked");

        // Seeing the real value, taking the data out, and erasing the person are admin-only and audited.
        var sensitive = endpoints.MapGroup("/api/admin/customers").RequireAuthorization("AdminOnly");
        sensitive.MapPost("/{userId:guid}/reveal", RevealAsync).WithName("RevealCustomerContact");
        sensitive.MapGet("/{userId:guid}/export", ExportAsync).WithName("ExportCustomerData");
        sensitive.MapPost("/{userId:guid}/anonymize", AnonymizeAsync).WithName("AnonymizeCustomer");
        return endpoints;
    }

    private static async Task<IResult> ListAsync(IdentityDbContext db, string? search, int? skip, int? take,
        CancellationToken cancellationToken)
    {
        var query = db.Users.AsNoTracking();
        var term = PersianText.ForSearch(search);
        if (term.Length > 0)
            query = query.Where(user => user.Email!.Contains(term) || user.DisplayName.Contains(term));

        var rows = await query.OrderBy(user => user.DisplayName)
            .Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(take ?? 50, 1, 200))
            .Select(user => new
            {
                user.Id,
                Email = user.Email ?? string.Empty,
                user.DisplayName,
                user.IsActive
            })
            .ToListAsync(cancellationToken);

        var ids = rows.Select(row => row.Id).ToArray();
        var counts = await db.Set<CustomerAddress>().AsNoTracking()
            .Where(address => ids.Contains(address.UserId))
            .GroupBy(address => address.UserId)
            .Select(group => new { UserId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.UserId, item => item.Count, cancellationToken);

        return Results.Ok(rows.Select(row => new
        {
            row.Id,
            Email = MaskEmail(row.Email),
            row.DisplayName,
            row.IsActive,
            AddressCount = counts.TryGetValue(row.Id, out var count) ? count : 0
        }));
    }

    private static async Task<IResult> GetMaskedAsync(Guid userId, IdentityDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null) return Results.NotFound();
        var addresses = await db.Set<CustomerAddress>().AsNoTracking()
            .Where(address => address.UserId == userId).ToListAsync(cancellationToken);
        return Results.Ok(new
        {
            user.Id,
            Email = MaskEmail(user.Email ?? string.Empty),
            user.DisplayName,
            user.IsActive,
            PhoneNumber = MaskPhone(user.PhoneNumber),
            Addresses = addresses.Select(Mask)
        });
    }

    private static async Task<IResult> RevealAsync(Guid userId, ClaimsPrincipal principal, IdentityDbContext db,
        IAuditWriter audit, HttpContext context, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null) return Results.NotFound();
        var addresses = await db.Set<CustomerAddress>().AsNoTracking()
            .Where(address => address.UserId == userId).ToListAsync(cancellationToken);

        await audit.RecordAsync("privacy.reveal", "customer", userId.ToString(),
            principal.FindFirstValue(ClaimTypes.NameIdentifier), principal.Identity?.Name,
            ipAddress: context.Connection.RemoteIpAddress?.ToString(), cancellationToken: cancellationToken);

        return Results.Ok(new
        {
            user.Id,
            Email = user.Email,
            user.DisplayName,
            user.IsActive,
            user.PhoneNumber,
            Addresses = addresses.Select(address => new
            {
                address.Id,
                address.ReceiverName,
                address.Phone,
                address.Province,
                address.City,
                address.PostalCode,
                address.Line1,
                address.Note,
                address.IsDefault
            })
        });
    }

    private static async Task<IResult> ExportAsync(Guid userId, ClaimsPrincipal principal, IdentityDbContext db,
        IAuditWriter audit, HttpContext context, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null) return Results.NotFound();
        var addresses = await db.Set<CustomerAddress>().AsNoTracking()
            .Where(address => address.UserId == userId).ToListAsync(cancellationToken);

        await audit.RecordAsync("privacy.export", "customer", userId.ToString(),
            principal.FindFirstValue(ClaimTypes.NameIdentifier), principal.Identity?.Name,
            ipAddress: context.Connection.RemoteIpAddress?.ToString(), cancellationToken: cancellationToken);

        // What this endpoint owns is the identity data. Orders, invoices and the wallet are exported
        // by their own modules so the person receives each record from the system that holds it.
        var document = new
        {
            exportedAt = DateTimeOffset.UtcNow,
            profile = new { user.Id, user.Email, user.DisplayName, user.PhoneNumber, user.IsActive },
            addresses = addresses.Select(address => new
            {
                address.ReceiverName,
                address.Phone,
                address.Province,
                address.City,
                address.PostalCode,
                address.Line1,
                address.Note,
                address.IsDefault
            }),
            note = "داده‌های سفارش، فاکتور و کیف پول از سرویس‌های مربوطه قابل دریافت است."
        };
        return Results.File(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(document,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true }),
            "application/json; charset=utf-8", $"customer-{userId:N}.json");
    }

    private static async Task<IResult> AnonymizeAsync(Guid userId, HttpRequest request, ClaimsPrincipal principal,
        IdentityDbContext db, IAuditWriter audit, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Headers["Idempotency-Key"].FirstOrDefault()))
            return Results.Problem("هدر Idempotency-Key الزامی است.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });

        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null) return Results.NotFound();

        var before = user.Email;
        var anonymous = $"deleted+{userId:N}@removed.invalid";
        user.Email = anonymous;
        user.UserName = anonymous;
        user.NormalizedEmail = anonymous.ToUpperInvariant();
        user.NormalizedUserName = anonymous.ToUpperInvariant();
        user.DisplayName = "کاربر حذف‌شده";
        user.PhoneNumber = null;
        user.IsActive = false;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        var addresses = await db.Set<CustomerAddress>().Where(address => address.UserId == userId)
            .ToListAsync(cancellationToken);
        db.Set<CustomerAddress>().RemoveRange(addresses);
        var tokens = await db.Set<RefreshToken>().Where(token => token.UserId == userId).ToListAsync(cancellationToken);
        foreach (var token in tokens) token.RevokedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        await audit.RecordAsync("privacy.anonymize", "customer", userId.ToString(),
            principal.FindFirstValue(ClaimTypes.NameIdentifier), principal.Identity?.Name,
            before: before, after: anonymous, cancellationToken: cancellationToken);

        return Results.Ok(new { userId, anonymizedAt = DateTimeOffset.UtcNow, removedAddresses = addresses.Count });
    }

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at switch
        {
            <= 0 => "***",
            _ => email[..1] + "***" + email[at..]
        };
    }

    private static string? MaskPhone(string? phone) => phone switch
    {
        null or { Length: < 7 } => phone is null ? null : "***",
        _ => phone[..4] + "***" + phone[^3..]
    };

    private static string MaskPostal(string postal) => postal.Length <= 4 ? "******" : postal[..2] + "******" + postal[^2..];

    private static object Mask(CustomerAddress address) => new
    {
        address.Id,
        address.ReceiverName,
        Phone = MaskPhone(address.Phone),
        address.Province,
        address.City,
        PostalCode = MaskPostal(address.PostalCode),
        Line1 = "نشانی محفوظ است",
        address.IsDefault
    };
}
