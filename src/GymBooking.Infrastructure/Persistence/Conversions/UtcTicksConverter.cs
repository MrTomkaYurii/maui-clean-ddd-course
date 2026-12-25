using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymBooking.Infrastructure.Persistence.Conversions;

/// <summary>
/// Зберігає <see cref="DateTimeOffset"/> як кількість тиків UTC (ціле число).
/// </summary>
/// <remarks>
/// SQLite не має типу для дати з часом, і EF Core за замовчуванням пише <c>DateTimeOffset</c> текстом
/// на кшталт «2027-02-01 09:00:00+02:00». Порівнювати і впорядковувати такий текст у SQL не можна:
/// провайдер відмовляється перекладати <c>&lt;</c>, <c>&gt;</c> і <c>ORDER BY</c> для цього типу.
/// Вбудований <c>DateTimeOffsetToBinaryConverter</c> дає число, але кодує місцевий час разом зі зміщенням,
/// тож заняття о 09:00+03:00 (літо) і о 08:30+02:00 (зима) у SQL упорядкувалися б неправильно.
/// Тики UTC монотонні й однозначні; зміщення не зберігається, бо час студії відновлює
/// <c>TimeProvider</c> під час показу (лекція 2, розділ 2.12).
/// </remarks>
internal sealed class UtcTicksConverter()
    : ValueConverter<DateTimeOffset, long>(
        value => value.UtcTicks,
        ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
