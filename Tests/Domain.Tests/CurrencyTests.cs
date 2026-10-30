using OnlineShop.Services.Cart.Domain.Carts;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Shared.Seedwork.ValueObjects;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class CurrencyTests
{
    [Fact]
    public void Currencies_are_equal_when_their_codes_match()
    {
        Assert.Equal(Currency.TOM, Currency.FromCode(" tom "));
        Assert.Equal(Currency.IRR, Currency.FromCode("IRR"));
        Assert.NotEqual(Currency.TOM, Currency.IRR);
    }

    [Fact]
    public void Money_converts_between_rial_and_toman()
    {
        var rial = Money.FromRial(12_500m);
        var toman = rial.ToToman();

        Assert.Equal(Currency.TOM, toman.Currency);
        Assert.Equal(1_250m, toman.Amount);
        Assert.Equal(12_500m, toman.ToRial().Amount);
        Assert.Same(toman, toman.ToToman());
    }

    [Fact]
    public void Cart_uses_the_configured_payment_currency()
    {
        var id = new CartId(Guid.NewGuid());

        Assert.Equal(Currency.IRR, Cart.Create(id).Currency);
        Assert.Equal(Currency.TOM, Cart.Create(id, Currency.TOM).Currency);
    }
}
