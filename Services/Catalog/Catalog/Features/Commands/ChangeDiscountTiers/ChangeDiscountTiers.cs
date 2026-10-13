using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

namespace OnlineShop.Services.Catalog.Features.Commands.ChangeDiscountTiers;

internal sealed record ChangeDiscountTiersRequest(Guid ProductId, IReadOnlyCollection<DiscountTierRequest> Tiers);
internal sealed record DiscountTierRequest(decimal MinimumQuantity, decimal Percentage);
internal sealed record ChangeDiscountTiersResponse(Guid ProductId, int TierCount);
internal sealed class ChangeDiscountTiersValidator : AbstractValidator<ChangeDiscountTiersRequest>
{ public ChangeDiscountTiersValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.Tiers).NotNull(); RuleForEach(x => x.Tiers).ChildRules(t => { t.RuleFor(x => x.MinimumQuantity).GreaterThan(0); t.RuleFor(x => x.Percentage).InclusiveBetween(0, 100); }); } }
internal sealed class ChangeDiscountTiersHandler(IWriteDbContext db)
{
    internal async Task<ChangeDiscountTiersResponse> HandleAsync(ChangeDiscountTiersRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); product.ChangeDiscountTiers(request.Tiers.Select(x => QuantityDiscountTier.Create(x.MinimumQuantity, x.Percentage))); await db.SaveChangesAsync(ct); return new(product.Id.Value, request.Tiers.Count); }
}
internal static class ChangeDiscountTiersEndpoint
{
    internal static async Task<IResult> HandleAsync(ChangeDiscountTiersRequest request, IValidator<ChangeDiscountTiersRequest> validator, ChangeDiscountTiersHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { return Results.Ok(await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
