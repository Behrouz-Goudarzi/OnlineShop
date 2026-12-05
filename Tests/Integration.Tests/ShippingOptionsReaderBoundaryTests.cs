using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class ShippingOptionsReaderBoundaryTests(ApiFixture fixture)
{
    [Fact]
    public async Task Slot_day_filters_match_the_requested_date_window_including_clamped_edges()
    {
        var city = $"Reader test {Guid.NewGuid():N}"[..24];
        await TestData.CreateDeliveryAsync(fixture.BackOffice, city);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var tomorrow = today.AddDays(1);
        var anyDaySlot = await CreateSlotAsync("Any day", null);
        var tomorrowSlot = await CreateSlotAsync("Tomorrow", (int)tomorrow.DayOfWeek);
        var edgeSlot = await CreateSlotAsync("Window edge", (int)today.AddDays(30).DayOfWeek);

        var oneDay = await ReadOptionsAsync(city, 1);
        var thirtyDays = await ReadOptionsAsync(city, 30);
        var clampedBeyondThirty = await ReadOptionsAsync(city, 99);

        Assert.Equal(new[] { tomorrow }, DatesFor(oneDay, anyDaySlot));
        Assert.Equal(new[] { tomorrow }, DatesFor(oneDay, tomorrowSlot));
        Assert.Empty(DatesFor(oneDay, edgeSlot));

        var expectedAnyDay = Enumerable.Range(0, 30).Select(tomorrow.AddDays).ToArray();
        var expectedWeekly = expectedAnyDay.Where(date => date.DayOfWeek == tomorrow.DayOfWeek).ToArray();
        Assert.Equal(expectedAnyDay, DatesFor(thirtyDays, anyDaySlot));
        Assert.Equal(expectedWeekly, DatesFor(thirtyDays, tomorrowSlot));
        Assert.Contains(today.AddDays(30), DatesFor(thirtyDays, edgeSlot));
        Assert.Equal(DatesFor(thirtyDays, anyDaySlot), DatesFor(clampedBeyondThirty, anyDaySlot));
        Assert.Equal(DatesFor(thirtyDays, tomorrowSlot), DatesFor(clampedBeyondThirty, tomorrowSlot));
    }

    private async Task<Guid> CreateSlotAsync(string name, int? dayOfWeek)
    {
        using var response = await fixture.BackOffice.Client.PostAsJsonAsync("/api/admin/shipping/slots", new
        {
            name = $"{name} {Guid.NewGuid():N}"[..24],
            dayOfWeek,
            startTime = "09:00:00",
            endTime = "12:00:00",
            capacity = 3
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> ReadOptionsAsync(string city, int daysAhead)
    {
        using var response = await fixture.Anonymous.Client.GetAsync(
            $"/api/shipping/options?city={Uri.EscapeDataString(city)}&subtotal=100&daysAhead={daysAhead}");
        Assert.True(response.IsSuccessStatusCode,
            $"Shipping options failed: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static DateOnly[] DatesFor(JsonElement options, Guid slotId) => options.GetProperty("slots")
        .EnumerateArray()
        .Where(slot => slot.GetProperty("id").GetGuid() == slotId)
        .Select(slot => DateOnly.Parse(slot.GetProperty("date").GetString()!))
        .Order()
        .ToArray();
}
