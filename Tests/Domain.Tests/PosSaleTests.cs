using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Domain;
using OnlineShop.Services.Pos.Persistence;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class PosSaleTests
{
    [Fact]
    public void Record_RequiresSplitPaymentsToEqualTheServerPricedTotal()
    {
        var line = PosSaleLine.Create(Guid.NewGuid(), "عدس", 100_000m, 2m, 200_000m);
        var payments = new[]
        {
            PosPayment.Create(PosPaymentMethod.Cash, 50_000m),
            PosPayment.Create(PosPaymentMethod.CardTerminal, 150_000m)
        };

        var sale = PosSale.Record(Guid.NewGuid(), Guid.NewGuid(), "cashier-1", "key-1", new string('A', 64),
            1, DateTimeOffset.UtcNow, [line], payments);

        Assert.Equal(200_000m, sale.Total);
        Assert.Equal(2, sale.Payments.Count);
        Assert.Throws<ArgumentException>(() => PosSale.Record(Guid.NewGuid(), Guid.NewGuid(), "cashier-1", "key-2",
            new string('B', 64), 2, DateTimeOffset.UtcNow, [line], [PosPayment.Create(PosPaymentMethod.Cash, 199_999m)]));
    }

    [Fact]
    public void CashierShift_TracksCashSalesInExpectedCloseBalance()
    {
        var shift = CashierShift.Open(Guid.NewGuid(), "cashier-1", 100_000m, DateTimeOffset.UtcNow);
        shift.RegisterCashSale(35_000m);
        shift.RegisterCashSale(10_000m);

        Assert.Equal(145_000m, shift.ExpectedCash);
        shift.Close(145_000m, shift.ExpectedCash, DateTimeOffset.UtcNow.AddSeconds(1));
        Assert.Throws<InvalidOperationException>(() => shift.RegisterCashSale(1m));
    }

    [Fact]
    public void PosModel_MapsReceiptSequenceAndSaleIdempotencyUniquely()
    {
        var options = new DbContextOptionsBuilder<PosDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PosModelTest;Trusted_Connection=True")
            .Options;
        using var db = new PosDbContext(options);

        var sale = db.Model.FindEntityType(typeof(PosSale));
        var sequence = db.Model.FindEntityType(typeof(PosReceiptSequence));
        Assert.NotNull(sale);
        Assert.NotNull(sequence);
        Assert.Contains(sale!.GetIndexes(), index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(PosSale.IdempotencyKey)));
        Assert.Contains(sale.GetIndexes(), index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(PosSale.ReceiptNumber)));
        Assert.Equal(nameof(PosReceiptSequence.TerminalId), Assert.Single(sequence!.FindPrimaryKey()!.Properties).Name);
    }
}
