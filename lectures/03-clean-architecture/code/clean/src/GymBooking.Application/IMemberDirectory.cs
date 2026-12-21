using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application;

/// <summary>Клієнт, якого можна вибрати на екрані запису: ідентифікатор та ім'я, більше нічого.</summary>
public sealed record MemberListItem(MemberId Id, string Name);

/// <summary>Порт: кого адміністратор може вибрати зі списку.</summary>
public interface IMemberDirectory
{
    Task<IReadOnlyList<MemberListItem>> GetAllAsync();
}
