using OnlineShop.Services.Pos.Domain;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class PosShiftTests
{
    [Fact]
    public void Close_RecordsCashDifferenceAndPreventsSecondClose()
    {
        var openedAt = DateTimeOffset.UtcNow;
        var shift = CashierShift.Open(Guid.NewGuid(), "cashier-1", 500_000m, openedAt);

        shift.Close(1_250_000m, 1_300_000m, openedAt.AddHours(8));

        Assert.False(shift.IsOpen);
        Assert.Equal(1_250_000m, shift.ClosingCash);
        Assert.Equal(-50_000m, shift.CashDifference);
        Assert.Throws<InvalidOperationException>(() => shift.Close(1_250_000m, 1_300_000m, openedAt.AddHours(9)));
    }

    [Fact]
    public void Open_RejectsNegativeOpeningCash()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CashierShift.Open(Guid.NewGuid(), "cashier-1", -1m, DateTimeOffset.UtcNow));
    }
}
