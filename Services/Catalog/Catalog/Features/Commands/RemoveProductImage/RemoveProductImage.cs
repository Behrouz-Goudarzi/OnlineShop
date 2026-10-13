using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Features.Commands.RemoveProductImage;

internal sealed record RemoveProductImageRequest(Guid ProductId, Guid ImageId);
internal sealed record RemoveProductImageResponse(Guid ProductId, Guid ImageId);
internal sealed class RemoveProductImageValidator : AbstractValidator<RemoveProductImageRequest>
{ public RemoveProductImageValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.ImageId).NotEmpty(); } }
internal sealed class RemoveProductImageHandler(IWriteDbContext db)
{
    internal async Task<RemoveProductImageResponse> HandleAsync(RemoveProductImageRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); product.RemoveImage(new ProductImageId(request.ImageId)); await db.SaveChangesAsync(ct); return new(product.Id.Value, request.ImageId); }
}
internal static class RemoveProductImageEndpoint
{
    internal static async Task<IResult> HandleAsync(RemoveProductImageRequest request, IValidator<RemoveProductImageRequest> validator, RemoveProductImageHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { await handler.HandleAsync(request, ct); return Results.NoContent(); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
