using Xunit;

namespace OnlineShop.Integration.Tests.Infrastructure;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class LocalDbMigrationFactAttribute : FactAttribute
{
    public LocalDbMigrationFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "Requires Windows LocalDB with a disposable test database.";
            return;
        }

        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")) ||
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")))
            Skip = "Requires the factory's unconfigured, fresh LocalDB path.";
    }
}
