using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Catalog.Domain.Products;

namespace OnlineShop.Services.Catalog.Features.Commands.UpdateProductDetails;

internal sealed record UpdateProductDetailsRequest(Guid ProductId, string Name, string Description);
internal sealed record UpdateProductDetailsResponse(Guid ProductId);
internal sealed class UpdateProductDetailsValidator : AbstractValidator<UpdateProductDetailsRequest>
{
    public UpdateProductDetailsValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
    }
}
internal sealed class UpdateProductDetailsHandler(IWriteDbContext db)
{
    internal async Task<UpdateProductDetailsResponse> HandleAsync(UpdateProductDetailsRequest request, CancellationToken ct)
    {
        var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct);
        product.UpdateDetails(request.Name, request.Description); await db.SaveChangesAsync(ct);
        return new(product.Id.Value);
    }
}
internal static class UpdateProductDetailsEndpoint
{
    internal static async Task<IResult> HandleAsync(UpdateProductDetailsRequest request, IValidator<UpdateProductDetailsRequest> validator, UpdateProductDetailsHandler handler, CancellationToken ct)
    {
        var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation;
        try { return Results.Ok(await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); }
    }
}
