using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.AddProductImage;

internal sealed record AddProductImageRequest(Guid ProductId, string Url, string? AlternativeText = null, bool IsDefault = false);
internal sealed record AddProductImageResponse(Guid ProductId, Guid ImageId, bool IsDefault);
internal sealed class AddProductImageValidator : AbstractValidator<AddProductImageRequest>
{ public AddProductImageValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.Url).NotEmpty().MaximumLength(2048); RuleFor(x => x.AlternativeText).MaximumLength(500); } }
internal sealed class AddProductImageHandler(IWriteDbContext db)
{
    internal async Task<AddProductImageResponse> HandleAsync(AddProductImageRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); var id = product.AddImage(request.Url, request.AlternativeText, request.IsDefault); await db.SaveChangesAsync(ct); return new(product.Id.Value, id.Value, product.DefaultImage?.Id == id); }
}
internal static class AddProductImageEndpoint
{
    internal static async Task<IResult> HandleAsync(AddProductImageRequest request, IValidator<AddProductImageRequest> validator, AddProductImageHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { return Results.Created($"/api/catalog/products/{request.ProductId}/images", await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
