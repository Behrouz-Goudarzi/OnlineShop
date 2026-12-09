using System.Globalization;

namespace OnlineShop.Services.Orders.Features.Orders;

internal static class OrderNumberFormatter
{
    internal static string Format(long value) => "ORD-" + value.ToString(CultureInfo.InvariantCulture);
}
