using GymBooking.Domain.SharedKernel;
using MediatR;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Команда: намір змінити стан системи. Ім'я — дієслово в наказовому способі
/// мовою домену (BookSession, CancelBooking). Команда без результату повертає лише
/// успіх або помилку. Для MediatR це запит із відповіддю <see cref="Result"/>.
/// </summary>
public interface ICommand : IRequest<Result>;

/// <summary>Команда, що в разі успіху повертає значення (наприклад, ідентифікатор нового агрегата).</summary>
/// <typeparam name="TResult">Тип значення, яке отримає викликач.</typeparam>
public interface ICommand<TResult> : IRequest<Result<TResult>>;
