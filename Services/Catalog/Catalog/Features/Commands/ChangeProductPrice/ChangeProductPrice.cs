using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.ChangeProductPrice;

internal sealed record ChangeProductPriceRequest(Guid ProductId, decimal Price, string? Reason = null);
internal sealed record ChangeProductPriceResponse(Guid ProductId, decimal Price);
internal sealed class ChangeProductPriceValidator : AbstractValidator<ChangeProductPriceRequest>
{
    public ChangeProductPriceValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.Price).GreaterThan(0); RuleFor(x => x.Reason).MaximumLength(500); }
}
internal sealed class ChangeProductPriceHandler(IWriteDbContext db)
{
    internal async Task<ChangeProductPriceResponse> HandleAsync(ChangeProductPriceRequest request, CancellationToken ct)
    {
        var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct);
        product.ChangePrice(request.Price, request.Reason ?? "Price changed"); await db.SaveChangesAsync(ct);
        return new(product.Id.Value, product.PricingPolicy.PricePerUnit);
    }
}
internal static class ChangeProductPriceEndpoint
{
    internal static async Task<IResult> HandleAsync(ChangeProductPriceRequest request, IValidator<ChangeProductPriceRequest> validator, ChangeProductPriceHandler handler, CancellationToken ct)
    {
        var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation;
        try { return Results.Ok(await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); }
    }
}
