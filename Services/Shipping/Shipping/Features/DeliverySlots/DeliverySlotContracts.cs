using FluentValidation;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using System.Linq.Expressions;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots;

public sealed record DeliverySlotRequest(string Name, int? DayOfWeek, TimeSpan StartTime, TimeSpan EndTime,
    int Capacity, Guid? ZoneId = null, Guid? MethodId = null);

internal sealed record DeliverySlotResponse(Guid Id, string Name, int? DayOfWeek, TimeSpan StartTime,
    TimeSpan EndTime, int Capacity, Guid? ZoneId, Guid? MethodId, bool Active);

internal sealed class DeliverySlotRequestValidator : AbstractValidator<DeliverySlotRequest>
{
    public DeliverySlotRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.DayOfWeek).InclusiveBetween(0, 6).When(x => x.DayOfWeek.HasValue);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
        RuleFor(x => x.Capacity).GreaterThan(0);
    }
}

internal static class DeliverySlotMappings
{
    internal static readonly Expression<Func<DeliverySlot, DeliverySlotResponse>> Selector = slot =>
        new(slot.Id, slot.Name, slot.DayOfWeek, slot.StartTime, slot.EndTime, slot.Capacity, slot.ZoneId,
            slot.MethodId, slot.Active);

    internal static DeliverySlotResponse ToResponse(this DeliverySlot slot) =>
        new(slot.Id, slot.Name, slot.DayOfWeek, slot.StartTime, slot.EndTime, slot.Capacity, slot.ZoneId,
            slot.MethodId, slot.Active);
}
