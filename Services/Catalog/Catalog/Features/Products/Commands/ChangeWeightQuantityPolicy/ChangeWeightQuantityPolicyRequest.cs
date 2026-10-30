namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeWeightQuantityPolicy;

internal sealed record ChangeWeightQuantityPolicyRequest(int DefaultWeightGrams, int WeightStepGrams);
