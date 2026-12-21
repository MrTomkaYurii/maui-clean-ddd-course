using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>Репозиторій агрегата «Абонемент».</summary>
public interface IMembershipRepository
{
    Task<Membership?> GetByIdAsync(MembershipId id, CancellationToken cancellationToken = default);

    /// <summary>Усі абонементи клієнта, від найстарішого до найновішого.</summary>
    Task<IReadOnlyList<Membership>> ListForMemberAsync(MemberId memberId, CancellationToken cancellationToken = default);

    void Add(Membership membership);
}
