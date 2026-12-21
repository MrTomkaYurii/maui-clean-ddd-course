using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.Ports;

/// <summary>
/// Довідник імен клієнтів для екранів Розкладу. Розклад знає клієнтів лише за MemberId,
/// а ім'я — дані контексту Абонементи, тож Розклад отримує їх через власний порт.
/// </summary>
public interface IMemberDirectory
{
    Task<IReadOnlyDictionary<MemberId, string>> GetNamesAsync(
        IReadOnlyCollection<MemberId> memberIds, CancellationToken cancellationToken = default);
}
