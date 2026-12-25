using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling.Events;

// Події контексту Розклад. Назви — з глосарію (docs/design/06-glossary.md).
// Події, які читають інші контексти (AttendanceMarked, NoShowRecorded, LateCancellationRecorded,
// MemberBooked, WaitlistPromoted, SessionCancelled), — опублікована мова: їхні поля змінюють
// лише за згодою контекстів-слухачів (таблиця 2.31).
// StartTime з'явився у версії 1.1. Події версії 1.0, які ще лежать в outbox, його не мають,
// тому поле необов'язкове і стоїть останнім: null означає «година невідома».

public sealed record HallAdded(HallId HallId, string Name, int MaxCapacity) : IDomainEvent;

public sealed record TrainerAdded(TrainerId TrainerId, string Name) : IDomainEvent;

public sealed record SessionScheduled(
    ClassSessionId SessionId,
    TrainerId TrainerId,
    HallId HallId,
    DateTimeOffset Start,
    TimeSpan Duration,
    int Capacity) : IDomainEvent;

public sealed record SessionRescheduled(
    ClassSessionId SessionId,
    DateTimeOffset PreviousStart,
    DateTimeOffset NewStart,
    IReadOnlyList<MemberId> AffectedMembers) : IDomainEvent;

public sealed record SessionCapacityChanged(ClassSessionId SessionId, int PreviousCapacity, int NewCapacity)
    : IDomainEvent;

public sealed record SessionCancelled(
    ClassSessionId SessionId,
    DateTimeOffset Start,
    string Reason,
    IReadOnlyList<MemberId> AffectedMembers,
    DateTimeOffset CancelledAt) : IDomainEvent;

public sealed record MemberBooked(
    ClassSessionId SessionId,
    BookingId BookingId,
    MemberId MemberId,
    DateTimeOffset SessionStart,
    DateTimeOffset BookedAt) : IDomainEvent;

public sealed record MemberWaitlisted(
    ClassSessionId SessionId,
    MemberId MemberId,
    int Position,
    DateTimeOffset WaitlistedAt) : IDomainEvent;

public sealed record BookingCancelled(
    ClassSessionId SessionId,
    BookingId BookingId,
    MemberId MemberId,
    DateTimeOffset CancelledAt) : IDomainEvent;

public sealed record LateCancellationRecorded(
    ClassSessionId SessionId,
    BookingId BookingId,
    MemberId MemberId,
    DateOnly SessionDate,
    DateTimeOffset CancelledAt,
    TimeOnly? StartTime = null) : IDomainEvent;

public sealed record WaitlistPromoted(
    ClassSessionId SessionId,
    BookingId BookingId,
    MemberId MemberId,
    DateTimeOffset SessionStart,
    DateTimeOffset PromotedAt) : IDomainEvent;

public sealed record AttendanceMarked(
    ClassSessionId SessionId,
    BookingId BookingId,
    MemberId MemberId,
    DateOnly SessionDate,
    DateTimeOffset MarkedAt,
    TimeOnly? StartTime = null) : IDomainEvent;

public sealed record NoShowRecorded(
    ClassSessionId SessionId,
    BookingId BookingId,
    MemberId MemberId,
    DateOnly SessionDate,
    DateTimeOffset RecordedAt,
    TimeOnly? StartTime = null) : IDomainEvent;
