using GymBooking.Domain.SharedKernel;
using MediatR;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Запит: питання до системи, що не змінює стану. Відповідь — DTO, а не агрегат,
/// щоб шар представлення не міг викликати доменні методи в обхід сценаріїв.
/// </summary>
/// <typeparam name="TResult">Тип відповіді.</typeparam>
public interface IQuery<TResult> : IRequest<Result<TResult>>;
