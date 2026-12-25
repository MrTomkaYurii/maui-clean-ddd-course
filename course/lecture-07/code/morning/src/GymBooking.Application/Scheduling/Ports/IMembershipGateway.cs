using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.Ports;

/// <summary>
/// Порт контексту Розклад до контексту Абонементи (ADR-0006). Розклад ставить лише одне
/// питання, своєю мовою: чи може клієнт відвідати заняття в цей день о цій годині? Як Абонементи на нього
/// відповідають (який абонемент, скільки візитів), Розклад не знає. Реалізація порту —
/// шар захисту (anti-corruption layer) у GymBooking.Infrastructure.Scheduling.
/// </summary>
public interface IMembershipGateway
{
    Task<AttendanceEligibility> CheckEligibilityAsync(
        MemberId memberId, DateOnly sessionDate, TimeOnly startTime, CancellationToken cancellationToken = default);
}
