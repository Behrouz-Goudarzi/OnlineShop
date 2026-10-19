using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features;

internal static class ShippingEndpoints
{
    public static IEndpointRouteBuilder MapShippingApiEndpoints(this IEndpointRouteBuilder e)
    {
        e.MapGet("/api/shipping/methods", (IShippingDbContext db, CancellationToken ct) => ListMethods(db, ct)).AllowAnonymous();
        e.MapGet("/api/shipping/zones", (IShippingDbContext db, CancellationToken ct) => ListZones(db, ct)).AllowAnonymous();
        e.MapGet("/api/shipping/slots", (Guid? zoneId, Guid? methodId, IShippingDbContext db, CancellationToken ct) => ListSlots(zoneId, methodId, db, ct)).AllowAnonymous();
        e.MapPost("/api/shipping/quote", QuoteAsync).AllowAnonymous().AddEndpointFilter<ValidationEndpointFilter<ShippingQuoteRequest>>();
        e.MapGet("/api/admin/shipping/methods", (IShippingDbContext db, CancellationToken ct) => db.Methods.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Name).Select(x => x.ToResponse()).ToListAsync(ct)).RequireAuthorization("BackOffice");
        e.MapGet("/api/admin/shipping/zones", (IShippingDbContext db, CancellationToken ct) => db.Zones.AsNoTracking().OrderBy(x => x.Name).Select(x => x.ToResponse()).ToListAsync(ct)).RequireAuthorization("BackOffice");
        e.MapGet("/api/admin/shipping/slots", (IShippingDbContext db, CancellationToken ct) => db.Slots.AsNoTracking().OrderBy(x => x.Name).Select(x => x.ToResponse()).ToListAsync(ct)).RequireAuthorization("BackOffice");
        MapCrud(e); return e;
    }
    private static void MapCrud(IEndpointRouteBuilder e)
    {
        e.MapPost("/api/admin/shipping/methods", CreateMethod).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<ShippingMethodRequest>>();
        e.MapPut("/api/admin/shipping/methods/{id:guid}", UpdateMethod).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<ShippingMethodRequest>>();
        e.MapDelete("/api/admin/shipping/methods/{id:guid}", (Guid id, IShippingDbContext db, CancellationToken ct) => DeleteMethod(id, db, ct)).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/methods/{id:guid}/activate", (Guid id, IShippingDbContext db, CancellationToken ct) => ChangeMethod(id, db, ct, x => x.Activate())).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/methods/{id:guid}/deactivate", (Guid id, IShippingDbContext db, CancellationToken ct) => ChangeMethod(id, db, ct, x => x.Deactivate())).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/zones", CreateZone).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<ShippingZoneRequest>>();
        e.MapPut("/api/admin/shipping/zones/{id:guid}", UpdateZone).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<ShippingZoneRequest>>();
        e.MapDelete("/api/admin/shipping/zones/{id:guid}", (Guid id, IShippingDbContext db, CancellationToken ct) => DeleteZone(id, db, ct)).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/zones/{id:guid}/activate", (Guid id, IShippingDbContext db, CancellationToken ct) => ChangeZone(id, db, ct, x => x.Activate())).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/zones/{id:guid}/deactivate", (Guid id, IShippingDbContext db, CancellationToken ct) => ChangeZone(id, db, ct, x => x.Deactivate())).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/slots", CreateSlot).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<DeliverySlotRequest>>();
        e.MapPut("/api/admin/shipping/slots/{id:guid}", UpdateSlot).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<DeliverySlotRequest>>();
        e.MapDelete("/api/admin/shipping/slots/{id:guid}", (Guid id, IShippingDbContext db, CancellationToken ct) => DeleteSlot(id, db, ct)).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/slots/{id:guid}/activate", (Guid id, IShippingDbContext db, CancellationToken ct) => ChangeSlot(id, db, ct, x => x.Activate())).RequireAuthorization("BackOffice");
        e.MapPost("/api/admin/shipping/slots/{id:guid}/deactivate", (Guid id, IShippingDbContext db, CancellationToken ct) => ChangeSlot(id, db, ct, x => x.Deactivate())).RequireAuthorization("BackOffice");
    }
    private static Task<List<ShippingMethodResponse>> ListMethods(IShippingDbContext db, CancellationToken ct) => db.Methods.AsNoTracking().Where(x => x.Active).OrderBy(x => x.SortOrder).ThenBy(x => x.Name).Select(x => x.ToResponse()).ToListAsync(ct);
    private static Task<List<ShippingZoneResponse>> ListZones(IShippingDbContext db, CancellationToken ct) => db.Zones.AsNoTracking().Where(x => x.Active).OrderBy(x => x.Name).Select(x => x.ToResponse()).ToListAsync(ct);
    private static async Task<IResult> ListSlots(Guid? zoneId, Guid? methodId, IShippingDbContext db, CancellationToken ct) { if (zoneId.HasValue && !await db.Zones.AnyAsync(x => x.Id == zoneId && x.Active, ct) || methodId.HasValue && !await db.Methods.AnyAsync(x => x.Id == methodId && x.Active, ct)) return Results.NotFound(); return Results.Ok(await db.Slots.AsNoTracking().Where(x => x.Active).OrderBy(x => x.StartTime).Select(x => x.ToResponse()).ToListAsync(ct)); }
    private static async Task<IResult> QuoteAsync(ShippingQuoteRequest request, IShippingDbContext db, CancellationToken ct) { var zone = await db.Zones.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.ZoneId && x.Active, ct); var method = await db.Methods.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.MethodId && x.Active, ct); if (zone is null || method is null) return Results.NotFound(); var fee = method.FreeOverAmount.HasValue && request.Subtotal >= method.FreeOverAmount.Value ? 0 : method.BaseFee; return Results.Ok(new ShippingQuoteResponse(zone.Id, method.Id, request.Subtotal, fee)); }
    private static async Task<IResult> CreateMethod(ShippingMethodRequest r, IShippingDbContext db, CancellationToken ct) { var x = ShippingMethod.Create(r.Name, r.Code, r.Description, r.DeliveryType, r.BaseFee, r.FreeOverAmount, r.EstimatedDays, r.SortOrder); db.Methods.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/admin/shipping/methods/{x.Id}", x.ToResponse()); }
    private static async Task<IResult> UpdateMethod(Guid id, ShippingMethodRequest r, IShippingDbContext db, CancellationToken ct) { var x = await db.Methods.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); x.Update(r.Name, r.Code, r.Description, r.DeliveryType, r.BaseFee, r.FreeOverAmount, r.EstimatedDays, r.SortOrder); await db.SaveChangesAsync(ct); return Results.Ok(x.ToResponse()); }
    private static async Task<IResult> ChangeMethod(Guid id, IShippingDbContext db, CancellationToken ct, Action<ShippingMethod> change) { var x = await db.Methods.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); change(x); await db.SaveChangesAsync(ct); return Results.Ok(x.ToResponse()); }
    private static async Task<IResult> DeleteMethod(Guid id, IShippingDbContext db, CancellationToken ct) { var x = await db.Methods.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); db.Methods.Remove(x); await db.SaveChangesAsync(ct); return Results.NoContent(); }
    private static async Task<IResult> CreateZone(ShippingZoneRequest r, IShippingDbContext db, CancellationToken ct) { var x = ShippingZone.Create(r.Name, r.Code, r.Province, r.City); db.Zones.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/admin/shipping/zones/{x.Id}", x.ToResponse()); }
    private static async Task<IResult> UpdateZone(Guid id, ShippingZoneRequest r, IShippingDbContext db, CancellationToken ct) { var x = await db.Zones.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); x.Update(r.Name, r.Code, r.Province, r.City); await db.SaveChangesAsync(ct); return Results.Ok(x.ToResponse()); }
    private static async Task<IResult> ChangeZone(Guid id, IShippingDbContext db, CancellationToken ct, Action<ShippingZone> change) { var x = await db.Zones.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); change(x); await db.SaveChangesAsync(ct); return Results.Ok(x.ToResponse()); }
    private static async Task<IResult> DeleteZone(Guid id, IShippingDbContext db, CancellationToken ct) { var x = await db.Zones.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); db.Zones.Remove(x); await db.SaveChangesAsync(ct); return Results.NoContent(); }
    private static async Task<IResult> CreateSlot(DeliverySlotRequest r, IShippingDbContext db, CancellationToken ct) { var x = DeliverySlot.Create(r.Name, r.DayOfWeek, r.StartTime, r.EndTime, r.Capacity); db.Slots.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/admin/shipping/slots/{x.Id}", x.ToResponse()); }
    private static async Task<IResult> UpdateSlot(Guid id, DeliverySlotRequest r, IShippingDbContext db, CancellationToken ct) { var x = await db.Slots.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); x.Update(r.Name, r.DayOfWeek, r.StartTime, r.EndTime, r.Capacity); await db.SaveChangesAsync(ct); return Results.Ok(x.ToResponse()); }
    private static async Task<IResult> ChangeSlot(Guid id, IShippingDbContext db, CancellationToken ct, Action<DeliverySlot> change) { var x = await db.Slots.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); change(x); await db.SaveChangesAsync(ct); return Results.Ok(x.ToResponse()); }
    private static async Task<IResult> DeleteSlot(Guid id, IShippingDbContext db, CancellationToken ct) { var x = await db.Slots.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); db.Slots.Remove(x); await db.SaveChangesAsync(ct); return Results.NoContent(); }
}
