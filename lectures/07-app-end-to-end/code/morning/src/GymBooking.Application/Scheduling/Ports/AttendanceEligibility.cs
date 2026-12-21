using GymBooking.Application.Errors;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.Ports;

/// <summary>Причина, з якої клієнт не може відвідати заняття, мовою контексту Розклад.</summary>
public enum IneligibilityReason
{
    MemberNotFound,
    NoValidMembership,
    MembershipFrozen,
    VisitsExhausted,
    OutsidePlanHours,
}

/// <summary>Відповідь шлюзу: так або ні з причиною.</summary>
public sealed record AttendanceEligibility
{
    private AttendanceEligibility(IneligibilityReason? reason) => Reason = reason;

    public static AttendanceEligibility Allowed { get; } = new((IneligibilityReason?)null);

    public IneligibilityReason? Reason { get; }

    public bool CanAttend => Reason is null;

    public static AttendanceEligibility Denied(IneligibilityReason reason) => new(reason);
}

/// <summary>Переклад причини в помилку, яку побачить адміністратор.</summary>
public static class IneligibilityReasonExtensions
{
    public static Error ToError(this IneligibilityReason reason) => reason switch
    {
        IneligibilityReason.MemberNotFound => ApplicationErrors.MemberNotFound,
        IneligibilityReason.NoValidMembership => ApplicationErrors.NoValidMembership,
        IneligibilityReason.MembershipFrozen => ApplicationErrors.MembershipFrozenOnDate,
        IneligibilityReason.VisitsExhausted => ApplicationErrors.VisitsExhausted,
        IneligibilityReason.OutsidePlanHours => ApplicationErrors.OutsidePlanHours,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Невідома причина."),
    };
}
