namespace OnlineShop.Shared.Seedwork.Errors;

/// <summary>
/// A business rule was violated. Carries the stable <see cref="ErrorCodes"/> value and the HTTP
/// status the API should answer with, so the handler never has to guess from the message text.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string code, string message, int statusCode = 409)
        : base(message)
    {
        Code = string.IsNullOrWhiteSpace(code) ? ErrorCodes.RequestInvalid : code;
        StatusCode = statusCode;
    }

    public string Code { get; }

    public int StatusCode { get; }

    public static DomainException NotFound(string code, string message) => new(code, message, 404);

    public static DomainException Invalid(string code, string message) => new(code, message, 400);

    public static DomainException Conflict(string code, string message) => new(code, message, 409);
}
