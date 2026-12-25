using GymBooking.Application.Abstractions.Messaging;

namespace GymBooking.Application.Diagnostics.GetFailedEvents;

/// <summary>
/// Події, після яких потрібне рішення людини: обробник відмовив або вичерпав спроби.
/// Приклад: клієнт прийшов, а списати візит нема з чого. Обробник запиту — в інфраструктурі,
/// бо стан доставки знає лише outbox.
/// </summary>
public sealed record GetFailedEvents(int Limit = 50) : IQuery<IReadOnlyList<FailedEventDto>>;

/// <param name="EventType">Назва події, наприклад AttendanceMarked; екран перекладає її сам.</param>
/// <param name="WillRetry">true — застосунок спробує ще раз під час запуску; false — чекає на людину.</param>
public sealed record FailedEventDto(
    Guid Id, string EventType, DateTimeOffset OccurredAt, int Attempts, string Error, bool WillRetry);
