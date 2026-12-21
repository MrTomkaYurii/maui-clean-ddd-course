using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Повідомлення журналу шару збереження. Генератор LoggerMessage створює методи без boxing
/// і без розбору шаблону під час кожного виклику; якщо рівень вимкнено, аргументи не обчислюються.
/// </summary>
internal static partial class PersistenceLog
{
    [LoggerMessage(EventId = 5001, Level = LogLevel.Information, Message = "Застосовую міграції: {Count}, остання {Latest}")]
    public static partial void ApplyingMigrations(this ILogger logger, int count, string latest);

    [LoggerMessage(EventId = 5005, Level = LogLevel.Information, Message = "Заповнено ключі пошуку для клієнтів: {Count}")]
    public static partial void SearchKeysFilled(this ILogger logger, int count);

    [LoggerMessage(EventId = 5002, Level = LogLevel.Information, Message = "Дозавантажено подій з outbox: {Count}")]
    public static partial void OutboxRedelivered(this ILogger logger, int count);

    [LoggerMessage(EventId = 5003, Level = LogLevel.Warning,
        Message = "Реакція на подію {EventType} завершилася бізнес-помилкою: {Errors}")]
    public static partial void HandlerReturnedError(this ILogger logger, string eventType, string errors);

    [LoggerMessage(EventId = 5004, Level = LogLevel.Error,
        Message = "Обробник події {EventType} кинув виняток; подію буде повторено")]
    public static partial void HandlerThrew(this ILogger logger, Exception exception, string eventType);
}
