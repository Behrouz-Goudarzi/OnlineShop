using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;

namespace OnlineShop.Services.Catalog.Features.Commands.AddDiscountPolicy;

internal sealed record AddDiscountPolicyRequest(Guid ProductId, string Name, string Kind, string Type, decimal Value, DateTimeOffset StartsAt, DateTimeOffset? EndsAt = null, decimal? MinimumQuantity = null, int Priority = 0, bool IsStackable = false);
internal sealed record AddDiscountPolicyResponse(Guid ProductId, Guid PolicyId);
internal sealed class AddDiscountPolicyValidator : AbstractValidator<AddDiscountPolicyRequest>
{ public AddDiscountPolicyValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.Name).NotEmpty().MaximumLength(200); RuleFor(x => x.Kind).Must(x => x is "General" or "Campaign" or "Seasonal"); RuleFor(x => x.Type).Must(x => x is "Percentage" or "FixedAmount"); RuleFor(x => x.Value).GreaterThanOrEqualTo(0); RuleFor(x => x.EndsAt).GreaterThan(x => x.StartsAt).When(x => x.EndsAt.HasValue); RuleFor(x => x.MinimumQuantity).GreaterThan(0).When(x => x.MinimumQuantity.HasValue); } }
internal sealed class AddDiscountPolicyHandler(IWriteDbContext db)
{
    internal async Task<AddDiscountPolicyResponse> HandleAsync(AddDiscountPolicyRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); var kind = request.Kind switch { "General" => DiscountPolicyKind.General, "Campaign" => DiscountPolicyKind.Campaign, "Seasonal" => DiscountPolicyKind.Seasonal, _ => throw new ArgumentException("Unsupported discount kind.") }; var type = request.Type == "Percentage" ? DiscountType.Percentage : DiscountType.FixedAmount; var id = product.AddDiscountPolicy(request.Name, kind, type, request.Value, request.StartsAt, request.EndsAt, request.MinimumQuantity, request.Priority, request.IsStackable); await db.SaveChangesAsync(ct); return new(product.Id.Value, id.Value); }
}
internal static class AddDiscountPolicyEndpoint
{
    internal static async Task<IResult> HandleAsync(AddDiscountPolicyRequest request, IValidator<AddDiscountPolicyRequest> validator, AddDiscountPolicyHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { return Results.Created($"/api/catalog/products/{request.ProductId}/discount-policies", await handler.HandleAsync(request, ct)); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
