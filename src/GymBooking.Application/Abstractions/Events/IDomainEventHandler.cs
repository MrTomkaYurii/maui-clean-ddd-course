using System.Diagnostics.CodeAnalysis;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Events;

/// <summary>
/// Обробник доменної події: реакція іншого агрегата або контексту на факт, що вже стався.
/// Виконується після фіксації транзакції, у якій подія виникла, тож зміни, які він робить,
/// належать уже новій транзакції (узгодженість у кінцевому підсумку, правило 4 Вернона).
/// </summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Суфікс EventHandler у .NET зарезервовано для делегатів подій C#. Тут це обробник доменної події, і назва з єдиної мови DDD важливіша.")]
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task<Result> HandleAsync(TEvent domainEvent, CancellationToken cancellationToken = default);
}
