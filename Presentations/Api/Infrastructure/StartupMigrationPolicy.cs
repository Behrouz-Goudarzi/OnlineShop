using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace OnlineShop.Api.Infrastructure;

public static class StartupMigrationPolicy
{
    public const string ConfigurationKey = "Database:MigrateOnStartup";

    public static async Task RunIfAllowedAsync(IConfiguration configuration, IHostEnvironment environment,
        Func<Task> migrate)
    {
        var rawValue = configuration[ConfigurationKey];
        if (rawValue is null)
            return;

        if (string.IsNullOrWhiteSpace(rawValue) || !bool.TryParse(rawValue, out var enabled))
            throw new InvalidOperationException(
                $"Configuration '{ConfigurationKey}' must be true or false in environment '{environment.EnvironmentName}'.");

        if (!enabled)
            return;

        if (!environment.IsDevelopment())
            throw new InvalidOperationException(
                $"Configuration '{ConfigurationKey}' cannot be true in environment '{environment.EnvironmentName}'.");

        await migrate();
    }
}
