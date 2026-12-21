using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Membership.CheckVisitAllowance;
using GymBooking.Application.Scheduling.Ports;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Infrastructure.Scheduling;

/// <summary>
/// Шар захисту між контекстами (ADR-0006). Лише тут сходяться мова Розкладу
/// (AttendanceEligibility, IneligibilityReason) і мова Абонементів (VisitAllowance).
/// Якщо Абонементи колись замінить зовнішня система, зміниться тільки цей клас.
/// </summary>
public sealed class MembershipGateway(IDispatcher dispatcher) : IMembershipGateway
{
    public async Task<AttendanceEligibility> CheckEligibilityAsync(
        MemberId memberId, DateOnly sessionDate, TimeOnly startTime, CancellationToken cancellationToken = default)
    {
        var answer = await dispatcher.QueryAsync<CheckVisitAllowance, VisitAllowance>(
            new CheckVisitAllowance(memberId, sessionDate, startTime), cancellationToken);
        if (answer.IsFailure)
        {
            throw new InvalidOperationException($"Контекст Абонементи не відповів: {answer.Error}.");
        }

        return answer.Value switch
        {
            VisitAllowance.Allowed => AttendanceEligibility.Allowed,
            VisitAllowance.MemberNotFound => AttendanceEligibility.Denied(IneligibilityReason.MemberNotFound),
            VisitAllowance.NoValidMembership => AttendanceEligibility.Denied(IneligibilityReason.NoValidMembership),
            VisitAllowance.Frozen => AttendanceEligibility.Denied(IneligibilityReason.MembershipFrozen),
            VisitAllowance.VisitsExhausted => AttendanceEligibility.Denied(IneligibilityReason.VisitsExhausted),
            VisitAllowance.OutsidePlanHours => AttendanceEligibility.Denied(IneligibilityReason.OutsidePlanHours),
            _ => throw new InvalidOperationException($"Невідома відповідь Абонементів: {answer.Value}."),
        };
    }
}
