using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership.Events;

// Події контексту Абонементи. MembershipFrozen читає Розклад (docs/design/04-context-map.md, зв'язок 3).

public sealed record MemberRegistered(MemberId MemberId, string Name, DateTimeOffset RegisteredAt) : IDomainEvent;

public sealed record MembershipPurchased(
    MembershipId MembershipId,
    MemberId MemberId,
    string PlanName,
    int? Visits,
    DateOnly ValidFrom,
    DateOnly ValidTo) : IDomainEvent;

public sealed record VisitConsumed(
    MembershipId MembershipId,
    MemberId MemberId,
    Guid BookingReference,
    DateOnly VisitDate,
    int? RemainingVisits) : IDomainEvent;

public sealed record VisitsExhausted(MembershipId MembershipId, MemberId MemberId) : IDomainEvent;

public sealed record MembershipFrozen(
    MembershipId MembershipId,
    MemberId MemberId,
    DateOnly FrozenFrom,
    DateOnly FrozenTo,
    DateOnly NewValidTo) : IDomainEvent;

public sealed record MembershipExpired(MembershipId MembershipId, MemberId MemberId, DateOnly ExpiredOn)
    : IDomainEvent;
