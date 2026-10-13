using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace OnlineShop.Services.Catalog.Features.Commands.CreateProduct;

internal static class CreateProductEndpoint
{
    internal static async Task<IResult> HandleAsync(
        CreateProductRequest request,
        IValidator<CreateProductRequest> validator,
        CreateProductHandler handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var validation = await CommandEndpointHelpers.Validate(request, validator, cancellationToken);
        if (validation is not null) return validation;

        try
        {
            var response = await handler.HandleAsync(request, cancellationToken);
            return Results.Created($"/api/catalog/products/{response.ProductId}", response);
        }
        catch (Exception exception)
        {
            return CommandEndpointHelpers.DomainError(exception);
        }
    }
}
