using Microsoft.Extensions.Logging;

namespace GymBooking.Maui.Services;

/// <summary>
/// Повідомлення журналу проєкту MAUI. Генератор LoggerMessage створює методи без розбору шаблону
/// під час кожного виклику. Номери подій 1000–1099 належать інтерфейсу, 5000–5099 — збереженню даних.
/// Жодне повідомлення не містить імен і телефонів: у журнал потрапляють назви операцій і екранів.
/// </summary>
internal static partial class AppLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Error, Message = "Помилка під час появи сторінки {Page}")]
    public static partial void PageAppearingFailed(ILogger logger, Exception exception, string page);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Critical, Message = "Застосунок зупиняється через необроблений виняток")]
    public static partial void UnhandledException(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Error, Message = "Виняток у фоновій задачі, яку ніхто не очікував")]
    public static partial void UnobservedTaskException(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Information, Message = "Запуск: версія {Version}, збірка {Build}")]
    public static partial void Started(ILogger logger, string version, string build);
}
