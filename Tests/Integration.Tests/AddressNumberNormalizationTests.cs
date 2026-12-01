using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class AddressNumberNormalizationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Persian_digits_in_phone_and_postal_code_are_stored_as_ascii_digits()
    {
        var customer = await TestData.RegisterCustomerAsync(fixture);
        using var created = await customer.PostJsonAsync("/api/addresses", new
        {
            receiverName = "مشتری آزمون",
            phone = "۰۹۱۲۳۴۵۶۷۸۹",
            province = "تهران",
            city = "تهران",
            postalCode = "۱۲۳۴۵۶۷۸۹۰",
            line1 = "خیابان نمونه، پلاک ۱۲"
        });

        await created.ExpectAsync(HttpStatusCode.Created, "save an address with Persian digits");
        var address = await created.JsonAsync();
        Assert.Equal("09123456789", address.GetProperty("phone").GetString());
        Assert.Equal("1234567890", address.GetProperty("postalCode").GetString());
    }
}
