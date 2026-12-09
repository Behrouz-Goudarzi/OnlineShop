using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using OnlineShop.Api.Infrastructure;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class StartupMigrationPolicyTests
{
    public static TheoryData<string, string?, bool, bool> MigrationCases => new()
    {
        { "Development", null, false, false },
        { "Development", "false", false, false },
        { "Development", "true", true, false },
        { "Production", null, false, false },
        { "Production", "false", false, false },
        { "Production", "true", false, true },
        { "Staging", null, false, false },
        { "Staging", "false", false, false },
        { "Staging", "true", false, true },
        { "Preview", null, false, false },
        { "Preview", "false", false, false },
        { "Preview", "true", false, true }
    };

    public static TheoryData<string, string> InvalidValueCases => new()
    {
        { "Development", string.Empty },
        { "Development", "   " },
        { "Development", "enabled" },
        { "Production", string.Empty },
        { "Production", "   " },
        { "Production", "enabled" },
        { "Staging", string.Empty },
        { "Staging", "   " },
        { "Staging", "enabled" },
        { "Preview", string.Empty },
        { "Preview", "   " },
        { "Preview", "enabled" }
    };

    [Theory]
    [MemberData(nameof(MigrationCases))]
    public async Task Migration_callback_runs_only_for_explicit_development_true(string environmentName,
        string? configuredValue, bool expectMigration, bool expectRejection)
    {
        var configuration = CreateConfiguration(configuredValue);
        var environment = new TestHostEnvironment(environmentName);
        var migrationCalls = 0;

        if (expectRejection)
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                StartupMigrationPolicy.RunIfAllowedAsync(configuration, environment, () =>
                {
                    migrationCalls++;
                    return Task.CompletedTask;
                }));
            Assert.Contains(StartupMigrationPolicy.ConfigurationKey, exception.Message);
            Assert.Contains(environmentName, exception.Message);
        }
        else
        {
            await StartupMigrationPolicy.RunIfAllowedAsync(configuration, environment, () =>
            {
                migrationCalls++;
                return Task.CompletedTask;
            });
        }

        Assert.Equal(expectMigration ? 1 : 0, migrationCalls);
    }

    [Theory]
    [MemberData(nameof(InvalidValueCases))]
    public async Task Empty_or_invalid_setting_stops_in_every_environment(string environmentName, string value)
    {
        var configuration = CreateConfiguration(value);
        var environment = new TestHostEnvironment(environmentName);
        var migrationCalls = 0;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            StartupMigrationPolicy.RunIfAllowedAsync(configuration, environment, () =>
            {
                migrationCalls++;
                return Task.CompletedTask;
            }));

        Assert.Contains(StartupMigrationPolicy.ConfigurationKey, exception.Message);
        Assert.Contains(environmentName, exception.Message);
        Assert.Equal(0, migrationCalls);
    }

    [Fact]
    public void Production_true_from_real_api_entry_point_fails_before_database_work()
    {
        var configuration = BuildStartupConfiguration("true", "NotAConnectionString=database-access-sentinel");
        using var factory = new StartupMigrationWebApplicationFactory("Production", configuration);

        var exception = Record.Exception(() => factory.CreateClient());

        Assert.NotNull(exception);
        var exceptionChain = GetExceptionChain(exception!).ToArray();
        var guardException = Assert.Single(exceptionChain, item =>
            item.Message.Contains(StartupMigrationPolicy.ConfigurationKey, StringComparison.Ordinal));
        Assert.Contains("Production", guardException.Message);
        Assert.DoesNotContain("NotAConnectionString",
            string.Join(Environment.NewLine, exceptionChain.Select(item => item.Message)));
        Assert.DoesNotContain("SqlException",
            string.Join(Environment.NewLine, exceptionChain.Select(item => item.GetType().Name)));
    }

    [LocalDbMigrationFact]
    public async Task Development_true_from_real_api_entry_point_runs_migrations()
    {
        var database = await CreateFreshDatabaseAsync();
        try
        {
            var configuration = BuildStartupConfiguration("true", database.ConnectionString);
            using (var factory = new StartupMigrationWebApplicationFactory("Development", configuration))
            using (var client = factory.CreateClient())
            using (var response = await client.GetAsync("/health/live"))
            {
                Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
            }

            await using var connection = new SqlConnection(database.ConnectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand("""
                SELECT COUNT(*)
                FROM [dbo].[__EFMigrationsHistory]
                WHERE [MigrationId] = N'20261210000000_AddOrderNumber';
                """, connection);
            Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    private static IConfiguration CreateConfiguration(string? configuredValue)
    {
        var values = new Dictionary<string, string?>();
        if (configuredValue is not null)
            values[StartupMigrationPolicy.ConfigurationKey] = configuredValue;
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static IReadOnlyDictionary<string, string?> BuildStartupConfiguration(string migrationSetting,
        string connectionString)
    {
        var settings = new Dictionary<string, string?>
        {
            [StartupMigrationPolicy.ConfigurationKey] = migrationSetting,
            ["Authentication:SigningKey"] = "startup-policy-integration-test-signing-key-0123456789",
            ["Authentication:Issuer"] = "OnlineShop.Api.StartupMigrationPolicyTests",
            ["Seed:CreateDemoUsers"] = "false",
            ["Seed:StorefrontContent"] = "false",
            ["AllowedHosts"] = "*",
            ["Cors:Origins:0"] = "http://localhost"
        };
        foreach (var module in new[]
                 {
                     "Catalog", "Inventory", "Accounting", "Orders", "Payments", "Cart", "Identity",
                     "Engagement", "Content", "Advertising", "Shipping", "SiteSettings", "Audit",
                     "Promotions", "Returns", "Loyalty"
                 })
            settings[$"ConnectionStrings:{module}"] = connectionString;
        return settings;
    }

    private static IEnumerable<Exception> GetExceptionChain(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            yield return current;
    }

    private static async Task<TestDatabase> CreateFreshDatabaseAsync()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));
        var databaseName = $"StartupMigrationPolicy_{Guid.NewGuid():N}";
        var masterBuilder = new SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB",
            InitialCatalog = "master",
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 5
        };
        await using var masterConnection = new SqlConnection(masterBuilder.ConnectionString);
        await masterConnection.OpenAsync();
        await using (var create = new SqlCommand($"CREATE DATABASE [{databaseName}];", masterConnection))
            await create.ExecuteNonQueryAsync();

        var databaseBuilder = new SqlConnectionStringBuilder(masterBuilder.ConnectionString)
        {
            InitialCatalog = databaseName,
            MultipleActiveResultSets = true
        };
        return new TestDatabase(databaseName, databaseBuilder.ConnectionString, masterBuilder.ConnectionString);
    }

    private static async Task DropDatabaseAsync(TestDatabase database)
    {
        await using var connection = new SqlConnection(database.MasterConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            $"ALTER DATABASE [{database.Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database.Name}];",
            connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class StartupMigrationWebApplicationFactory(string environmentName,
        IReadOnlyDictionary<string, string?> settings) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environmentName);
            foreach (var (key, value) in settings)
                builder.UseSetting(key, value);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
        }
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "StartupMigrationPolicyTests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed record TestDatabase(string Name, string ConnectionString, string MasterConnectionString);
}
