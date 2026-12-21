namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Команда: намір змінити стан системи. Ім'я — дієслово в наказовому способі
/// мовою домену (BookSession, CancelBooking). Команда без результату повертає лише
/// успіх або помилку.
/// </summary>
public interface ICommand;

/// <summary>Команда, що в разі успіху повертає значення (наприклад, ідентифікатор нового агрегата).</summary>
/// <typeparam name="TResult">Тип значення, яке отримає викликач.</typeparam>
public interface ICommand<TResult>;
