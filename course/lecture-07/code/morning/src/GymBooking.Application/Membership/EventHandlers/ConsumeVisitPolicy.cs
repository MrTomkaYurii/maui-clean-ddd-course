using GymBooking.Application.Abstractions.Events;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Errors;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.EventHandlers;

/// <summary>
/// Політика P2: візит списується, коли клієнт прийшов, не прийшов або скасував запис пізно.
/// Три події контексту Розклад — один обробник у контексті Абонементи. Розклад нічого
/// не знає про цього слухача: він лише публікує факти (опублікована мова, лекція 3, розділ 3.16).
/// </summary>
public sealed class ConsumeVisitPolicy(IMembershipRepository memberships, IUnitOfWork unitOfWork) :
    IDomainEventHandler<AttendanceMarked>,
    IDomainEventHandler<NoShowRecorded>,
    IDomainEventHandler<LateCancellationRecorded>
{
    public Task<Result> HandleAsync(AttendanceMarked domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        return ConsumeAsync(
            domainEvent.MemberId, domainEvent.BookingId, domainEvent.SessionDate, domainEvent.StartTime, cancellationToken);
    }

    public Task<Result> HandleAsync(NoShowRecorded domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        return ConsumeAsync(
            domainEvent.MemberId, domainEvent.BookingId, domainEvent.SessionDate, domainEvent.StartTime, cancellationToken);
    }

    public Task<Result> HandleAsync(LateCancellationRecorded domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        return ConsumeAsync(
            domainEvent.MemberId, domainEvent.BookingId, domainEvent.SessionDate, domainEvent.StartTime, cancellationToken);
    }

    private async Task<Result> ConsumeAsync(
        MemberId memberId, BookingId bookingId, DateOnly visitDate, TimeOnly? startTime, CancellationToken cancellationToken)
    {
        var all = await memberships.ListForMemberAsync(memberId, cancellationToken);

        // Повторна доставка тієї самої події: візит уже списано з одного з абонементів.
        if (all.Any(m => m.ConsumedBookings.Contains(bookingId.Value)))
        {
            return Result.Success();
        }

        // Якщо чинних абонементів кілька, списуємо з того, що закінчується раніше.
        var target = all
            .Where(m => m.CanAttendAt(visitDate, startTime))
            .OrderBy(m => m.Validity.End)
            .FirstOrDefault();
        if (target is null)
        {
            return ApplicationErrors.NoMembershipForVisit;
        }

        var consumed = target.ConsumeVisit(bookingId.Value, visitDate, startTime);
        if (consumed.IsFailure)
        {
            return consumed;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
