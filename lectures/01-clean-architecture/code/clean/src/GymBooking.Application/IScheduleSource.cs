using GymBooking.Domain;

namespace GymBooking.Application;

/// <summary>Порт: звідки брати заняття. Чим він виконаний, шар застосунку не знає.</summary>
public interface IScheduleSource
{
    Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day);
    Task<ClassSession?> FindAsync(long sessionId);
    Task SaveAsync(ClassSession session);
}
