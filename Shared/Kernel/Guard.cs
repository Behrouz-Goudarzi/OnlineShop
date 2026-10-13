namespace OnlineShop.Shared.Kernel;

public static class Guard
{
    public static string NotEmpty(string? value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Value cannot be empty.", parameterName)
            : value.Trim();

    public static decimal Positive(decimal value, string parameterName) =>
        value <= 0 ? throw new ArgumentOutOfRangeException(parameterName, "Value must be positive.") : value;
}
