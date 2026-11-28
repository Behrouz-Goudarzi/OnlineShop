using Microsoft.Extensions.Options;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Channels;

/// <summary>
/// D-09 in one place: the amount ceiling and the enabled cities come from
/// <c>Payments:CodMaxAmount</c> and <c>Payments:CodCities</c>. An empty city list means every city is
/// served; an unknown city (null) is allowed only while the address slice cannot supply one yet.
/// </summary>
internal sealed class CashOnDeliveryPolicy(IOptions<PaymentsOptions> options) : ICashOnDeliveryPolicy
{
    public CashOnDeliveryDecision Evaluate(decimal orderTotal, string? city)
    {
        var settings = options.Value;
        if (orderTotal > settings.CodMaxAmount)
            return new CashOnDeliveryDecision(false,
                "پرداخت در محل برای سفارش‌های بالای سقف تعیین‌شده فعال نیست. لطفاً پرداخت آنلاین را انتخاب کنید.",
                "payment.cod_limit");

        var cities = settings.CodCities ?? [];
        if (cities.Length == 0 || string.IsNullOrWhiteSpace(city))
            return new CashOnDeliveryDecision(true, null, null);

        var allowed = cities.Any(candidate => string.Equals(candidate?.Trim(), city.Trim(), StringComparison.OrdinalIgnoreCase));
        return allowed
            ? new CashOnDeliveryDecision(true, null, null)
            : new CashOnDeliveryDecision(false,
                "پرداخت در محل برای این شهر فعال نیست. لطفاً پرداخت آنلاین را انتخاب کنید.", "payment.cod_city");
    }
}
