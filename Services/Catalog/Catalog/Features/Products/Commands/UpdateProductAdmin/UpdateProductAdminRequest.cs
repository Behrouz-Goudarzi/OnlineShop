namespace OnlineShop.Services.Catalog.Features.Products.Commands.UpdateProductAdmin;

/// <summary>
/// One admin save: details, category, price, weight policy and quantity tiers in a single transaction,
/// so a half-applied edit can never leave the product in a state the editor did not intend.
/// </summary>
internal sealed record UpdateProductAdminRequest(
    string Name,
    string Description,
    Guid? CategoryId,
    decimal Price,
    decimal MinimumQuantity,
    decimal QuantityIncrement,
    IReadOnlyCollection<UpdateProductAdminTier>? QuantityDiscounts = null);

internal sealed record UpdateProductAdminTier(decimal MinimumQuantity, decimal Percentage);
