using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddProductImage;


internal sealed class AddProductImageValidator : AbstractValidator<AddProductImageRequest>
{
    public AddProductImageValidator()
    {
        RuleFor(request => request.Url).NotEmpty().MaximumLength(2048);
        RuleFor(request => request.AlternativeText).MaximumLength(500);
    }
}

