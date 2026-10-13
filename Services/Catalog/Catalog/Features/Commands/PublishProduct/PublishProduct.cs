using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.PublishProduct;

internal sealed record PublishProductRequest(Guid ProductId);
internal sealed record PublishProductResponse(Guid ProductId, string Status);
internal sealed class PublishProductValidator : AbstractValidator<PublishProductRequest> { public PublishProductValidator() => RuleFor(x => x.ProductId).NotEmpty(); }
internal sealed class PublishProductHandler(IWriteDbContext db)
{
    internal async Task<PublishProductResponse> HandleAsync(PublishProductRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); product.Publish(); await db.SaveChangesAsync(ct); return new(product.Id.Value, product.Status.Name); }
}
internal static class PublishProductEndpoint
{
    internal static async Task<IResult> HandleAsync(PublishProductRequest request, IValidator<PublishProductRequest> validator, PublishProductHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { return Results.Ok(await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
