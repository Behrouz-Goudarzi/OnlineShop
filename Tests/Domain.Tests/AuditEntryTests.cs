using OnlineShop.Services.Audit.Domain;
using Xunit;

namespace OnlineShop.Domain.Tests;

public class AuditEntryTests
{
    [Fact]
    public void Create_requires_an_action()
    {
        var error = Assert.Throws<ArgumentException>(() => AuditEntry.Create("  ", "catalog"));
        Assert.Equal("action", error.ParamName);
    }

    [Fact]
    public void Create_requires_an_entity_type()
    {
        var error = Assert.Throws<ArgumentException>(() => AuditEntry.Create("PUT /api/x", ""));
        Assert.Equal("entityType", error.ParamName);
    }

    [Fact]
    public void Create_defaults_to_utc_now_and_records_the_status()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var entry = AuditEntry.Create("PUT /api/catalog/products/1/price", "catalog", statusCode: 204);
        var after = DateTimeOffset.UtcNow.AddSeconds(1);

        Assert.InRange(entry.OccurredAt, before, after);
        Assert.Equal(204, entry.StatusCode);
        Assert.NotEqual(Guid.Empty, entry.Id);
    }

    [Fact]
    public void Create_trims_whitespace_and_strips_control_characters()
    {
        var entry = AuditEntry.Create("  PUT /api/x\u0001 ", "  catalog  ", actorName: "\u0007admin\u0007");

        Assert.Equal("PUT /api/x", entry.Action);
        Assert.Equal("catalog", entry.EntityType);
        Assert.Equal("admin", entry.ActorName);
    }

    [Fact]
    public void Create_caps_long_payloads_instead_of_failing()
    {
        var payload = new string('a', 5000);
        var entry = AuditEntry.Create("PUT /api/x", "catalog", before: payload, after: payload);

        Assert.Equal(4000, entry.Before!.Length);
        Assert.Equal(4000, entry.After!.Length);
    }

    [Fact]
    public void Create_leaves_optional_fields_null_when_blank()
    {
        var entry = AuditEntry.Create("PUT /api/x", "catalog", entityId: "   ", actorId: "");

        Assert.Null(entry.EntityId);
        Assert.Null(entry.ActorId);
    }
}
