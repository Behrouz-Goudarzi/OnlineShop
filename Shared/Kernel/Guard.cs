namespace OnlineShop.Shared.Kernel;

public static class Guard
{
    public static string NotEmpty(string? value, string parameterName) =>
        Trimmed(value, parameterName);

    private static string Trimmed(string? value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        return value.Trim();
    }

    public static decimal Positive(decimal value, string parameterName)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, 0, parameterName);
        return value;
    }
}
