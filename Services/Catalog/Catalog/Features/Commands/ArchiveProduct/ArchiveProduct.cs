using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.ArchiveProduct;

internal sealed record ArchiveProductRequest(Guid ProductId);
internal sealed record ArchiveProductResponse(Guid ProductId, string Status);
internal sealed class ArchiveProductValidator : AbstractValidator<ArchiveProductRequest> { public ArchiveProductValidator() => RuleFor(x => x.ProductId).NotEmpty(); }
internal sealed class ArchiveProductHandler(IWriteDbContext db)
{
    internal async Task<ArchiveProductResponse> HandleAsync(ArchiveProductRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); product.Archive(); await db.SaveChangesAsync(ct); return new(product.Id.Value, product.Status.Name); }
}
internal static class ArchiveProductEndpoint
{
    internal static async Task<IResult> HandleAsync(ArchiveProductRequest request, IValidator<ArchiveProductRequest> validator, ArchiveProductHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { return Results.Ok(await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
