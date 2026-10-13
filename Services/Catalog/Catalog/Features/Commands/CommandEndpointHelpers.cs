using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace OnlineShop.Services.Catalog.Features.Commands;

internal static class CommandEndpointHelpers
{
    internal static async Task<IResult?> Validate<TRequest>(
        TRequest request, IValidator<TRequest> validator, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        return result.IsValid ? null : Results.ValidationProblem(result.ToDictionary());
    }

    internal static IResult DomainError(Exception exception) => exception switch
    {
        KeyNotFoundException => Results.NotFound(),
        InvalidOperationException => Results.Conflict(new { error = exception.Message }),
        ArgumentException => Results.BadRequest(new { error = exception.Message }),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
}
