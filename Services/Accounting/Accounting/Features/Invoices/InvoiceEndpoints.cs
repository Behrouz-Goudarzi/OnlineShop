using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Accounting.Domain.Invoices;
using OnlineShop.Services.Accounting.Domain.Invoices.Enumerations;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Accounting.Persistence;

namespace OnlineShop.Services.Accounting.Features.Invoices;

internal sealed record InvoiceLineRow(Guid ProductId, string ProductName, decimal Quantity, decimal UnitPrice,
    decimal LineDiscount, decimal TaxRate, decimal TaxAmount, decimal LineTotal);

internal sealed record InvoiceResponse(Guid Id, string Number, int FiscalYear, string Kind, string Status, Guid OrderId,
    string CustomerName, string Currency, decimal Subtotal, decimal Discount, decimal Shipping, decimal Tax,
    decimal Total, DateTimeOffset IssuedAt, IReadOnlyList<InvoiceLineRow> Lines);

internal sealed record InvoiceListRow(Guid Id, string Number, int FiscalYear, Guid OrderId, string CustomerName,
    decimal Total, string Currency, DateTimeOffset IssuedAt);

/// <summary>
/// §7 invoice reads and the PDF. A customer sees only their own invoice; back office sees every one.
/// The lookup filters by owner, so an invoice id alone is never enough (IDOR).
/// </summary>
internal static class InvoiceEndpoints
{
    internal static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/invoices").RequireAuthorization("CustomerOrBackOffice");
        group.MapGet("", ListAsync).WithName("ListInvoices");
        group.MapGet("/{invoiceId:guid}", GetAsync).WithName("GetInvoice");
        group.MapGet("/{invoiceId:guid}/pdf", GetPdfAsync).WithName("GetInvoicePdf");
        return endpoints;
    }

    private static async Task<IResult> ListAsync(AccountingDbContext db, ClaimsPrincipal principal,
        CancellationToken cancellationToken, Guid? orderId = null)
    {
        var isBackOffice = IsBackOffice(principal);
        Guid? customerId = CustomerId(principal);
        if (!isBackOffice && customerId is null) return Results.Forbid();

        IQueryable<Invoice> query = db.Set<Invoice>();
        if (!isBackOffice) query = query.Where(invoice => invoice.CustomerId == customerId);
        if (orderId is { } id && id != Guid.Empty) query = query.Where(invoice => invoice.OrderId == id);

        var rows = await query.OrderByDescending(invoice => invoice.IssuedAt).Take(200)
            .Select(invoice => new InvoiceListRow(invoice.Id.Value, invoice.Number, invoice.FiscalYear, invoice.OrderId,
                invoice.CustomerName, invoice.Total, invoice.Currency, invoice.IssuedAt))
            .ToListAsync(cancellationToken);
        return Results.Ok(rows);
    }

    private static async Task<IResult> GetAsync(Guid invoiceId, AccountingDbContext db, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(db, invoiceId, principal, cancellationToken);
        return invoice is null ? Results.NotFound() : Results.Ok(ToResponse(invoice));
    }

    private static async Task<IResult> GetPdfAsync(Guid invoiceId, AccountingDbContext db, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(db, invoiceId, principal, cancellationToken);
        if (invoice is null) return Results.NotFound();

        var pdf = InvoicePdfRenderer.Render(invoice, "فروشگاه آنلاین");
        return Results.File(pdf, "application/pdf", $"invoice-{invoice.Number}.pdf");
    }

    private static async Task<Invoice?> LoadAsync(AccountingDbContext db, Guid invoiceId, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var isBackOffice = IsBackOffice(principal);
        Guid? customerId = CustomerId(principal);
        if (!isBackOffice && customerId is null) return null;

        var query = db.Set<Invoice>().Include(invoice => invoice.Lines)
            .Where(invoice => invoice.Id == InvoiceId.From(invoiceId));
        if (!isBackOffice) query = query.Where(invoice => invoice.CustomerId == customerId);
        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    private static bool IsBackOffice(ClaimsPrincipal principal) =>
        principal.IsInRole("BackOffice") || principal.IsInRole("Admin");

    private static Guid? CustomerId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static InvoiceResponse ToResponse(Invoice invoice) =>
        new(invoice.Id.Value, invoice.Number, invoice.FiscalYear, invoice.Kind.ToString(), invoice.Status.ToString(),
            invoice.OrderId, invoice.CustomerName, invoice.Currency, invoice.Subtotal, invoice.Discount,
            invoice.Shipping, invoice.Tax, invoice.Total, invoice.IssuedAt,
            invoice.Lines.Select(line => new InvoiceLineRow(line.ProductId, line.ProductName, line.Quantity,
                line.UnitPrice, line.LineDiscount, line.TaxRate, line.TaxAmount, line.LineTotal)).ToArray());
}
