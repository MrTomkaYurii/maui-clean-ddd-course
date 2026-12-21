using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Membership.GetMemberNames;
using GymBooking.Application.Scheduling.Ports;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Infrastructure.Scheduling;

/// <summary>Адаптер порту IMemberDirectory: бере імена в контексту Абонементи через його опублікований запит.</summary>
public sealed class MemberDirectory(IDispatcher dispatcher) : IMemberDirectory
{
    public async Task<IReadOnlyDictionary<MemberId, string>> GetNamesAsync(
        IReadOnlyCollection<MemberId> memberIds, CancellationToken cancellationToken = default)
    {
        var names = await dispatcher.QueryAsync<GetMemberNames, IReadOnlyDictionary<MemberId, string>>(
            new GetMemberNames(memberIds), cancellationToken);
        return names.IsSuccess ? names.Value : new Dictionary<MemberId, string>();
    }
}
