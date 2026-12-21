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
        var wanted = query.MemberIds.ToHashSet();
        IReadOnlyDictionary<MemberId, string> names = (await members.ListAsync(cancellationToken))
            .Where(m => wanted.Contains(m.Id))
            .ToDictionary(m => m.Id, m => m.Name.Value);
        return Result.Success(names);
    }
}
