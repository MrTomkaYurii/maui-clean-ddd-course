using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>Репозиторій агрегата «Клієнт».</summary>
public interface IMemberRepository
{
    Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken = default);

    /// <summary>Пошук за телефоном для правила BR-13 «один телефон — один клієнт».</summary>
    Task<Member?> GetByPhoneAsync(PhoneNumber phone, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Member>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Клієнти з переліку ідентифікаторів; невідомі ідентифікатори пропускаються. Відбір виконує сховище.</summary>
    Task<IReadOnlyList<Member>> ListByIdsAsync(
        IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken = default);

    void Add(Member member);
}
