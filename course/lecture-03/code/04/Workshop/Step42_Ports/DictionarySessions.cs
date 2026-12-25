namespace GymBooking.Workshop.Step42_Ports;

/// <summary>Найпростіший репозиторій: словник «ідентифікатор, агрегат».</summary>
public sealed class DictionarySessions : IClassSessionRepository
{
    private readonly Dictionary<ClassSessionId, ClassSession> _items = [];

    public Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<IReadOnlyList<ClassSession>> ListStartingBetweenAsync(
        DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ClassSession>>(
            _items.Values.Where(s => s.Slot.Start >= fromInclusive && s.Slot.Start < toExclusive).ToList());

    public void Add(ClassSession session) => _items.Add(session.Id, session);
}
