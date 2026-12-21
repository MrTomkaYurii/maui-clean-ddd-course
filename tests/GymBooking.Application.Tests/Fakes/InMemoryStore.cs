using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Application.Tests.Fakes;

/// <summary>
/// «База даних» тесту: звичайні списки агрегатів. Репозиторії повертають ті самі
/// екземпляри, що й зберігають, як це робить трекер змін EF Core у межах одного запиту.
/// </summary>
public sealed class InMemoryStore
{
    public List<ClassSession> Sessions { get; } = [];

    public List<Trainer> Trainers { get; } = [];

    public List<Hall> Halls { get; } = [];

    public List<Member> Members { get; } = [];

    public List<MembershipAggregate> Memberships { get; } = [];

    public IEnumerable<GymBooking.Domain.SharedKernel.IDomainEvent> TakeAllEvents()
    {
        var events = new List<GymBooking.Domain.SharedKernel.IDomainEvent>();
        Collect(Sessions, s => s.DomainEvents, s => s.ClearDomainEvents());
        Collect(Trainers, t => t.DomainEvents, t => t.ClearDomainEvents());
        Collect(Halls, h => h.DomainEvents, h => h.ClearDomainEvents());
        Collect(Members, m => m.DomainEvents, m => m.ClearDomainEvents());
        Collect(Memberships, m => m.DomainEvents, m => m.ClearDomainEvents());
        return events;

        void Collect<T>(
            List<T> items,
            Func<T, IReadOnlyCollection<GymBooking.Domain.SharedKernel.IDomainEvent>> read,
            Action<T> clear)
        {
            foreach (var item in items)
            {
                events.AddRange(read(item));
                clear(item);
            }
        }
    }
}
