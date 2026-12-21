using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Application.Tests.Fakes;

public sealed class InMemoryClassSessionRepository(InMemoryStore store) : IClassSessionRepository
{
    public Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Sessions.SingleOrDefault(s => s.Id == id));

    public Task<IReadOnlyList<ClassSession>> ListStartingBetweenAsync(
        DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ClassSession>>(
            store.Sessions.Where(s => s.Slot.Start >= fromInclusive && s.Slot.Start < toExclusive).ToList());

    public void Add(ClassSession session) => store.Sessions.Add(session);
}

public sealed class InMemoryTrainerRepository(InMemoryStore store) : ITrainerRepository
{
    public Task<Trainer?> GetByIdAsync(TrainerId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Trainers.SingleOrDefault(t => t.Id == id));

    public Task<IReadOnlyList<Trainer>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Trainer>>(store.Trainers.ToList());

    public void Add(Trainer trainer) => store.Trainers.Add(trainer);
}

public sealed class InMemoryHallRepository(InMemoryStore store) : IHallRepository
{
    public Task<Hall?> GetByIdAsync(HallId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Halls.SingleOrDefault(h => h.Id == id));

    public Task<IReadOnlyList<Hall>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Hall>>(store.Halls.ToList());

    public void Add(Hall hall) => store.Halls.Add(hall);
}

public sealed class InMemoryMemberRepository(InMemoryStore store) : IMemberRepository
{
    public Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Members.SingleOrDefault(m => m.Id == id));

    public Task<Member?> GetByPhoneAsync(PhoneNumber phone, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Members.SingleOrDefault(m => m.Phone == phone));

    public Task<IReadOnlyList<Member>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Member>>(store.Members.ToList());

    public Task<IReadOnlyList<Member>> ListByIdsAsync(
        IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Member>>(store.Members.Where(m => ids.Contains(m.Id)).ToList());

    public void Add(Member member) => store.Members.Add(member);
}

public sealed class InMemoryMembershipRepository(InMemoryStore store) : IMembershipRepository
{
    public Task<MembershipAggregate?> GetByIdAsync(MembershipId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(store.Memberships.SingleOrDefault(m => m.Id == id));

    public Task<IReadOnlyList<MembershipAggregate>> ListForMemberAsync(
        MemberId memberId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MembershipAggregate>>(
            store.Memberships.Where(m => m.MemberId == memberId).OrderBy(m => m.Validity.Start).ToList());

    public void Add(MembershipAggregate membership) => store.Memberships.Add(membership);
}
