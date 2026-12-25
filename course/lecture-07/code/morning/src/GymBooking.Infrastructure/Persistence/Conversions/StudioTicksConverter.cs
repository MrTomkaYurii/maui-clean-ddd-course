using GymBooking.Infrastructure.Time;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymBooking.Infrastructure.Persistence.Conversions;

/// <summary>
/// Зберігає момент як тики UTC, а повертає його за часом студії. Потрібен там, де модель питає
/// не лише «котрий момент», а й «яка це дата й година в студії»: початок заняття (BR-15).
/// </summary>
/// <remarks>
/// <see cref="UtcTicksConverter"/> повертав початок заняття зі зміщенням нуль. Момент був правильний,
/// але <c>TimeSlot.Date</c> і <c>TimeSlot.StartTime</c> рахувалися за Гринвічем: полудень у Києві
/// ставав десятою ранку, а заняття о 00:30 потрапляло на попередню дату.
/// </remarks>
internal sealed class StudioTicksConverter()
    : ValueConverter<DateTimeOffset, long>(
        value => value.UtcTicks,
        ticks => TimeZoneInfo.ConvertTime(new DateTimeOffset(ticks, TimeSpan.Zero), Zone))
{
    private static readonly TimeZoneInfo Zone = StudioTimeZone.Resolve();
}
