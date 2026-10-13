using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.AddBundleItem;

internal sealed record AddBundleItemRequest(Guid ProductId, Guid ComponentProductId, decimal Quantity);
internal sealed record AddBundleItemResponse(Guid ProductId, Guid ComponentProductId, decimal Quantity);
internal sealed class AddBundleItemValidator : AbstractValidator<AddBundleItemRequest>
{ public AddBundleItemValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.ComponentProductId).NotEmpty(); RuleFor(x => x.Quantity).GreaterThan(0); } }
internal sealed class AddBundleItemHandler(IWriteDbContext db)
{
    internal async Task<AddBundleItemResponse> HandleAsync(AddBundleItemRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); product.AddBundleItem(new(request.ComponentProductId), request.Quantity); await db.SaveChangesAsync(ct); return new(product.Id.Value, request.ComponentProductId, request.Quantity); }
}
internal static class AddBundleItemEndpoint
{
    internal static async Task<IResult> HandleAsync(AddBundleItemRequest request, IValidator<AddBundleItemRequest> validator, AddBundleItemHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { return Results.Created($"/api/catalog/products/{request.ProductId}/bundle-items", await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
