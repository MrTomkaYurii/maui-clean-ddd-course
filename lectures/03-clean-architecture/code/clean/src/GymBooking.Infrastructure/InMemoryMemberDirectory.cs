using GymBooking.Application;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Infrastructure;

/// <summary>Адаптер порту: кілька клієнтів для показу. Справжній список дадуть Абонементи.</summary>
internal sealed class InMemoryMemberDirectory : IMemberDirectory
{
    private readonly MemberListItem[] _members =
    [
        new(MemberId.New(), "Ігор Савчук"),
        new(MemberId.New(), "Олена Бойко"),
        new(MemberId.New(), "Тарас Коваль"),
    ];

    public Task<IReadOnlyList<MemberListItem>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<MemberListItem>>(_members);
}
