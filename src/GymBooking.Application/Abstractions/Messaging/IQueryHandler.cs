using GymBooking.Domain.SharedKernel;
using MediatR;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>Обробник запиту. Повертає Result, бо запитаного об'єкта може не бути.</summary>
public interface IQueryHandler<in TQuery, TResult> : IRequestHandler<TQuery, Result<TResult>>
    where TQuery : IQuery<TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);

    Task<Result<TResult>> IRequestHandler<TQuery, Result<TResult>>.Handle(
        TQuery request, CancellationToken cancellationToken) => HandleAsync(request, cancellationToken);
}
