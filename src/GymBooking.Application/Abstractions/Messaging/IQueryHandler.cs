using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>Обробник запиту. Повертає Result, бо запитаного об'єкта може не бути.</summary>
public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
