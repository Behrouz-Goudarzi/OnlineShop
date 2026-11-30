using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Shifts;

internal static class PosShiftLock
{
    public static Task<int> AcquireAsync(PosDbContext db, Guid shiftId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {string.Concat("pos.shift.", shiftId.ToString("N"))}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not acquire the POS shift lock.', 1;
            """, cancellationToken);
}
