using GymBooking.Domain.Scheduling;

namespace GymBooking.Application;

/// <summary>Порт: звідки брати заняття. Чим він виконаний, шар застосунку не знає.</summary>
public interface IScheduleSource
{
    Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day);

    /// <summary>Повертає null, якщо такого заняття немає.</summary>
    Task<ClassSession?> FindAsync(ClassSessionId id);

    Task SaveAsync(ClassSession session);
}
