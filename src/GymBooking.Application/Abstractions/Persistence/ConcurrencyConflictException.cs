namespace GymBooking.Application.Abstractions.Persistence;

/// <summary>
/// Хтось інший змінив той самий агрегат між завантаженням і збереженням
/// (наприклад, два адміністратори записали двох клієнтів на останнє місце).
/// Виняток кидає адаптер <see cref="IUnitOfWork"/>, перекладаючи виняток EF Core
/// мовою застосунку: шар Presentation не повинен знати про <c>DbUpdateConcurrencyException</c>.
/// Сценарій тут нічого не виправить; правильна реакція — перечитати дані й повторити дію (лекція 2, розділ 2.15).
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public const string DefaultMessage =
        "Дані щойно змінив інший користувач. Оновіть екран і повторіть дію.";

    public ConcurrencyConflictException()
        : base(DefaultMessage)
    {
    }

    public ConcurrencyConflictException(string message)
        : base(message)
    {
    }

    public ConcurrencyConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
