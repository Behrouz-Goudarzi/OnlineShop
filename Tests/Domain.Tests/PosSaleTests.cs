using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Metadata;
using OnlineShop.Services.Pos.Domain;
using OnlineShop.Services.Pos.Persistence;
using OnlineShop.Services.Pos.Persistence.Migrations;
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
    public void HeldBasket_CanOnlyBeResumedOnce()
    {
        var heldAt = DateTimeOffset.UtcNow;
        var line = PosHeldBasketLine.Create(Guid.NewGuid(), "عدس", "SKU-1", "12345678", "Kilogram",
            120_000m, 0.1m, 0.01m, 0.25m);
        var basket = PosHeldBasket.Hold(Guid.NewGuid(), Guid.NewGuid(), "cashier-1", heldAt, [line]);

        Assert.True(basket.IsHeld);
        Assert.Throws<ArgumentOutOfRangeException>(() => basket.Resume(heldAt.AddMinutes(-1)));
        basket.Resume(heldAt.AddMinutes(1));
        Assert.False(basket.IsHeld);
        Assert.Throws<InvalidOperationException>(() => basket.Resume(heldAt.AddMinutes(2)));
    }

    [Fact]
    public void PosSale_CashOnlyVoidRequiresReasonAndUpdatesShiftCash()
    {
        var now = DateTimeOffset.UtcNow;
        var line = PosSaleLine.Create(Guid.NewGuid(), "عدس", 100_000m, 1m, 100_000m);
        var sale = PosSale.Record(Guid.NewGuid(), Guid.NewGuid(), "cashier-1", "key-void", new string('C', 64),
            1, now, [line], [PosPayment.Create(PosPaymentMethod.Cash, 100_000m)]);
        var shift = CashierShift.Open(sale.TerminalId, "cashier-1", 0m, now);
        shift.RegisterCashSale(sale.Total);

        sale.Void("supervisor-1", "مبلغ اشتباه ثبت شد", now.AddMinutes(1));
        shift.RegisterCashRefund(sale.Total);

        Assert.NotNull(sale.VoidedAt);
        Assert.Equal("supervisor-1", sale.VoidedBy);
        Assert.Equal(0m, shift.ExpectedCash);
        Assert.Throws<InvalidOperationException>(() => sale.Void("supervisor-1", "تکرار", now.AddMinutes(2)));
    }

    [Fact]
    public void PosSale_RejectsVoidingMixedOrElectronicTenders()
    {
        var now = DateTimeOffset.UtcNow;
        var line = PosSaleLine.Create(Guid.NewGuid(), "عدس", 100_000m, 1m, 100_000m);
        var sale = PosSale.Record(Guid.NewGuid(), Guid.NewGuid(), "cashier-1", "key-card", new string('D', 64),
            1, now, [line], [PosPayment.Create(PosPaymentMethod.CardTerminal, 100_000m)]);

        Assert.Throws<InvalidOperationException>(() => sale.Void("supervisor-1", "تست", now.AddMinutes(1)));
        Assert.Null(sale.VoidedAt);
    }

    [Fact]
    public void PosModel_MapsReceiptSequenceAndSaleIdempotencyUniquely()
    {
        var options = new DbContextOptionsBuilder<PosDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PosModelTest;Trusted_Connection=True")
            .Options;
        using var db = new PosDbContext(options);

        var differ = db.GetService<IMigrationsModelDiffer>();
        var modelInitializer = db.GetService<IModelRuntimeInitializer>();
        var snapshotModel = modelInitializer.Initialize(new PosDbContextModelSnapshot().Model, designTime: true);
        var designModel = db.GetService<IDesignTimeModel>().Model;
        var schemaDifferences = differ.GetDifferences(snapshotModel.GetRelationalModel(), designModel.GetRelationalModel());
        var differenceDetails = schemaDifferences.Select(operation =>
        {
            var fields = operation.GetType().GetProperties()
                .Where(property => property.Name is "Name" or "Table" or "ColumnType" or "OldColumnType" or "IsNullable" or "IsUnique" or "Columns" or "Filter")
                .Select(property => $"{property.Name}={property.GetValue(operation)}");
            return $"{operation.GetType().Name}: {string.Join(", ", fields)}";
        });
        Assert.True(schemaDifferences.Count == 0, string.Join(Environment.NewLine, differenceDetails));

        var sale = db.Model.FindEntityType(typeof(PosSale));
        var sequence = db.Model.FindEntityType(typeof(PosReceiptSequence));
        var heldBasket = db.Model.FindEntityType(typeof(PosHeldBasket));
        Assert.NotNull(sale);
        Assert.NotNull(sequence);
        Assert.NotNull(heldBasket);
        Assert.Contains(sale!.GetIndexes(), index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(PosSale.IdempotencyKey)));
        Assert.Contains(sale.GetIndexes(), index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(PosSale.ReceiptNumber)));
        Assert.Equal(nameof(PosReceiptSequence.TerminalId), Assert.Single(sequence!.FindPrimaryKey()!.Properties).Name);
        Assert.Contains(heldBasket!.GetIndexes(), index => index.Properties.Select(property => property.Name)
            .SequenceEqual([nameof(PosHeldBasket.ShiftId), nameof(PosHeldBasket.ResumedAt)]));
        Assert.True(heldBasket.FindProperty(nameof(PosHeldBasket.Version))!.IsConcurrencyToken);
    }
}
