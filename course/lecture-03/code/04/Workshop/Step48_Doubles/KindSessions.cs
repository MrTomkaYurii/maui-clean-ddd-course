namespace GymBooking.Workshop.Step48_Doubles;

/// <summary>НЕ РОБІТЬ ТАК. Дублер, добріший за справжнє сховище: бере й верхню межу.</summary>
public sealed class KindSessions : IClassSessionRepository
{
    private readonly List<ClassSession> _items = [];

    public Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Find(s => s.Id == id));

    public Task<IReadOnlyList<ClassSession>> ListStartingBetweenAsync(
        DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ClassSession>>(
            _items.Where(s => s.Slot.Start >= fromInclusive && s.Slot.Start <= toExclusive).ToList());

    public void Add(ClassSession session) => _items.Add(session);
}
