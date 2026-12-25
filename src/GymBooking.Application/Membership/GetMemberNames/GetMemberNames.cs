using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.GetMemberNames;

/// <summary>Опублікований запит: імена клієнтів за ідентифікаторами. Невідомі ідентифікатори пропускаються.</summary>
public sealed record GetMemberNames(IReadOnlyCollection<MemberId> MemberIds)
    : IQuery<IReadOnlyDictionary<MemberId, string>>;

public sealed class GetMemberNamesHandler(IMemberRepository members)
    : IQueryHandler<GetMemberNames, IReadOnlyDictionary<MemberId, string>>
{
    public async Task<Result<IReadOnlyDictionary<MemberId, string>>> HandleAsync(
        GetMemberNames query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.MemberIds.Count == 0)
        {
            return Result.Success<IReadOnlyDictionary<MemberId, string>>(new Dictionary<MemberId, string>());
        }

        // Відбір за переліком виконує сховище (лекція 2, розділ 2.16): обробник не завантажує всіх клієнтів студії.
        IReadOnlyDictionary<MemberId, string> names = (await members.ListByIdsAsync(query.MemberIds, cancellationToken))
            .ToDictionary(m => m.Id, m => m.Name.Value);
        return Result.Success(names);
    }
}
