using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Features.Commands.SetDefaultProductImage;

internal sealed record SetDefaultProductImageRequest(Guid ProductId, Guid ImageId);
internal sealed record SetDefaultProductImageResponse(Guid ProductId, Guid ImageId);
internal sealed class SetDefaultProductImageValidator : AbstractValidator<SetDefaultProductImageRequest>
{ public SetDefaultProductImageValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.ImageId).NotEmpty(); } }
internal sealed class SetDefaultProductImageHandler(IWriteDbContext db)
{
    internal async Task<SetDefaultProductImageResponse> HandleAsync(SetDefaultProductImageRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); product.SetDefaultImage(new ProductImageId(request.ImageId)); await db.SaveChangesAsync(ct); return new(product.Id.Value, request.ImageId); }
}
internal static class SetDefaultProductImageEndpoint
{
    internal static async Task<IResult> HandleAsync(SetDefaultProductImageRequest request, IValidator<SetDefaultProductImageRequest> validator, SetDefaultProductImageHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { return Results.Ok(await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
