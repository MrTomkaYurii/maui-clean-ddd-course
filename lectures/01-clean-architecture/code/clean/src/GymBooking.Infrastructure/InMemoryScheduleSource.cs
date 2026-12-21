using GymBooking.Application;
using GymBooking.Domain;

namespace GymBooking.Infrastructure;

/// <summary>Адаптер порту: заняття живуть у пам'яті, доки працює застосунок. У лекції 5 його замінить база.</summary>
internal class InMemoryScheduleSource : IScheduleSource
{
    private readonly List<ClassSession> _sessions =
    [
        new() { Id = 1, Title = "Йога", StartsAt = DateTime.Today.AddHours(9), Capacity = 20 },
        new() { Id = 2, Title = "Пілатес", StartsAt = DateTime.Today.AddHours(12), Capacity = 12 },
        new() { Id = 3, Title = "Стретчинг", StartsAt = DateTime.Today.AddHours(19), Capacity = 12 },
    ];

    public Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day) =>
        Task.FromResult<IReadOnlyList<ClassSession>>(
            [.. _sessions.Where(s => DateOnly.FromDateTime(s.StartsAt) == day).OrderBy(s => s.StartsAt)]);

    public Task<ClassSession?> FindAsync(long sessionId) =>
        Task.FromResult(_sessions.Find(s => s.Id == sessionId));

    // У пам'яті зберігати нічого: сценарій уже змінив той самий об'єкт.
    public Task SaveAsync(ClassSession session) => Task.CompletedTask;
}
