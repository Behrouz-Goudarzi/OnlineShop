using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Shared.Seedwork.Web;

public sealed class ValidationEndpointFilter<TRequest>(IValidator<TRequest> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
            return Results.BadRequest(new { message = "درخواست نامعتبر است.", code = ErrorCodes.RequestInvalid });

        var validation = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (!validation.IsValid)
            return Results.ValidationProblem(
                validation.ToDictionary(),
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });

        return await next(context);
    }
}
