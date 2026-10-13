using FluentValidation;
using Microsoft.AspNetCore.Http;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Features.Commands.RemoveDiscountPolicy;

internal sealed record RemoveDiscountPolicyRequest(Guid ProductId, Guid PolicyId);
internal sealed record RemoveDiscountPolicyResponse(Guid ProductId, Guid PolicyId);
internal sealed class RemoveDiscountPolicyValidator : AbstractValidator<RemoveDiscountPolicyRequest>
{ public RemoveDiscountPolicyValidator() { RuleFor(x => x.ProductId).NotEmpty(); RuleFor(x => x.PolicyId).NotEmpty(); } }
internal sealed class RemoveDiscountPolicyHandler(IWriteDbContext db)
{
    internal async Task<RemoveDiscountPolicyResponse> HandleAsync(RemoveDiscountPolicyRequest request, CancellationToken ct)
    { var product = await Features.Commands.ProductCommandSupport.GetProductAsync(db, request.ProductId, ct); product.RemoveDiscountPolicy(new DiscountPolicyId(request.PolicyId)); await db.SaveChangesAsync(ct); return new(product.Id.Value, request.PolicyId); }
}
internal static class RemoveDiscountPolicyEndpoint
{
    internal static async Task<IResult> HandleAsync(RemoveDiscountPolicyRequest request, IValidator<RemoveDiscountPolicyRequest> validator, RemoveDiscountPolicyHandler handler, CancellationToken ct)
    { var validation = await Features.Commands.CommandEndpointHelpers.Validate(request, validator, ct); if (validation is not null) return validation; try { await handler.HandleAsync(request, ct); return Results.NoContent(); } catch (Exception e) { return Features.Commands.CommandEndpointHelpers.DomainError(e); } }
}
