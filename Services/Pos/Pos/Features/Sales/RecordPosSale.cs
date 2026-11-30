using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Pos.Domain;
using OnlineShop.Services.Pos.Features.Shifts;
using OnlineShop.Services.Pos.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Pricing;

namespace OnlineShop.Services.Pos.Features.Sales;

internal sealed record RecordPosSaleLineRequest(Guid ProductId, decimal Quantity);
internal sealed record RecordPosPaymentRequest(string Method, decimal Amount);
internal sealed record RecordPosSaleRequest(Guid ShiftId, IReadOnlyList<RecordPosSaleLineRequest> Lines,
    IReadOnlyList<RecordPosPaymentRequest> Payments);

internal static class RecordPosSale
{
    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/sales", HandleAsync).WithName("RecordPosSale");

    private static async Task<IResult> HandleAsync(RecordPosSaleRequest request, HttpRequest httpRequest,
        ClaimsPrincipal principal, PosDbContext db, IProductSnapshotReader products,
        IOptions<PricingOptions> pricingOptions, CancellationToken cancellationToken)
    {
        var key = httpRequest.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128)
            return Results.Problem("هدر Idempotency-Key الزامی و حداکثر ۱۲۸ کاراکتر است.", statusCode: StatusCodes.Status400BadRequest);
        var cashierId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();
        if (request.ShiftId == Guid.Empty || request.Lines is not { Count: > 0 and <= 100 } || request.Payments is not { Count: > 0 and <= 3 })
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["sale"] = ["شیفت، کالا و روش پرداخت معتبر الزامی است."] });
        if (request.Lines.Any(line => line.ProductId == Guid.Empty || line.Quantity <= 0)
            || request.Payments.Any(payment => payment.Amount <= 0 || !Enum.TryParse<PosPaymentMethod>(payment.Method, true, out var method) || !Enum.IsDefined(method)))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["sale"] = ["مقادیر کالا یا پرداخت معتبر نیست."] });

        var fingerprint = Fingerprint(request);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await AcquireApplicationLockAsync(db, $"pos.sale.key.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))}", cancellationToken);
            var previous = await db.PosSales.Include(x => x.Lines).Include(x => x.Payments)
                .SingleOrDefaultAsync(x => x.IdempotencyKey == key, cancellationToken);
            if (previous is not null)
            {
                if (!string.Equals(previous.CashierId, cashierId, StringComparison.Ordinal)
                    || !string.Equals(previous.RequestFingerprint, fingerprint, StringComparison.Ordinal))
                    return Results.Conflict(new { message = "این Idempotency-Key برای درخواست متفاوت یا صندوقدار دیگری استفاده شده است." });
                await transaction.CommitAsync(cancellationToken);
                return Results.Ok(ToResponse(previous));
            }

            await PosShiftLock.AcquireAsync(db, request.ShiftId, cancellationToken);
            var shift = await db.CashierShifts.SingleOrDefaultAsync(x => x.Id == request.ShiftId
                && x.CashierId == cashierId && x.ClosedAt == null, cancellationToken);
            if (shift is null) return Results.Conflict(new { message = "شیفت فعال متعلق به این صندوقدار پیدا نشد." });
            if (!await db.Terminals.AnyAsync(x => x.Id == shift.TerminalId && x.IsActive, cancellationToken))
                return Results.Conflict(new { message = "صندوق غیرفعال است." });

            var productIds = request.Lines.Select(line => line.ProductId).Distinct().ToArray();
            var snapshots = await products.GetManyAsync(productIds, cancellationToken);
            var snapshotById = snapshots.ToDictionary(product => product.ProductId);
            if (snapshotById.Count != productIds.Length) return Results.ValidationProblem(new Dictionary<string, string[]> { ["lines"] = ["یک یا چند کالا در کاتالوگ فعال نیست."] });

            var pricingLines = new List<PricingLineInput>(request.Lines.Count);
            foreach (var line in request.Lines)
            {
                var product = snapshotById[line.ProductId];
                pricingLines.Add(new PricingLineInput(product.ProductId, product.Name, product.UnitPrice, line.Quantity,
                    product.ByWeight, product.MinimumQuantity, product.Increment, product.MaximumQuantity, product.DiscountTiers));
            }

            CartQuoteResult quote;
            try { quote = PricingCalculator.Quote(pricingLines, pricingOptions.Value); }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return Results.Problem(exception.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
            }
            var payments = request.Payments.Select(payment => PosPayment.Create(
                Enum.Parse<PosPaymentMethod>(payment.Method, true), payment.Amount)).ToArray();
            if (payments.Sum(payment => payment.Amount) != quote.Total)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["payments"] = [$"جمع پرداخت‌ها باید برابر مبلغ فروش، {quote.Total} ریال باشد."] });

            await AcquireApplicationLockAsync(db, $"pos.receipt.{shift.TerminalId:N}", cancellationToken);
            var sequence = await db.ReceiptSequences.SingleOrDefaultAsync(x => x.TerminalId == shift.TerminalId, cancellationToken);
            if (sequence is null)
            {
                sequence = PosReceiptSequence.Start(shift.TerminalId);
                db.ReceiptSequences.Add(sequence);
            }
            var receiptNumber = sequence.TakeNext();
            var saleLines = quote.Lines.Select(line => PosSaleLine.Create(line.ProductId, line.Name,
                line.UnitPrice, line.Quantity, line.Net)).ToArray();
            var sale = PosSale.Record(shift.Id, shift.TerminalId, cashierId, key, fingerprint, receiptNumber,
                DateTimeOffset.UtcNow, saleLines, payments);
            shift.RegisterCashSale(payments.Where(payment => payment.Method == PosPaymentMethod.Cash).Sum(payment => payment.Amount));
            db.PosSales.Add(sale);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Created($"/api/pos/sales/{sale.Id}", ToResponse(sale));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(new { message = "شیفت هم‌زمان تغییر کرد؛ فروش را دوباره با همان Idempotency-Key ارسال کنید." });
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { message = "فروش هم‌زمان ثبت شد؛ درخواست را با همان Idempotency-Key تکرار کنید." });
        }
    }

    private static string Fingerprint(RecordPosSaleRequest request) => Convert.ToHexString(
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));

    private static object ToResponse(PosSale sale) => new
    {
        sale.Id, sale.ReceiptNumber, sale.Total, sale.CreatedAt, sale.VoidedAt, sale.VoidReason,
        Lines = sale.Lines.Select(line => new { line.ProductId, line.Name, line.UnitPrice, line.Quantity, line.LineTotal }),
        Payments = sale.Payments.Select(payment => new { Method = payment.Method.ToString(), payment.Amount })
    };

    private static Task AcquireApplicationLockAsync(PosDbContext db, string resource, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not acquire the POS sale lock.', 1;
            """, cancellationToken);
}
