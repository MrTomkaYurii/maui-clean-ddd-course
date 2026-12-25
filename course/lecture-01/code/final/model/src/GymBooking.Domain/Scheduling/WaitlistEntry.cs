using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Елемент листа очікування — дочірня сутність заняття. Порядок у листі визначає
/// порядок додавання; першим переводять того, хто став у лист раніше (BR-05).
/// </summary>
public sealed class WaitlistEntry : Entity<WaitlistEntryId>
{
    private WaitlistEntry(WaitlistEntryId id, MemberId memberId, DateTimeOffset joinedAt) : base(id)
    {
        MemberId = memberId;
        JoinedAt = joinedAt;
    }

    public MemberId MemberId { get; }

    public DateTimeOffset JoinedAt { get; }

    internal static WaitlistEntry Create(MemberId memberId, DateTimeOffset joinedAt) =>
        new(WaitlistEntryId.New(), memberId, joinedAt);
}
