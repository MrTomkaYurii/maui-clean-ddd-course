using GymBooking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GymBooking.Maui.Services;

/// <summary>
/// Звіт про неочікувані помилки: запис у журнал, зокрема у файл на пристрої (лекція 7, розділ 7.8).
/// Людина надсилає цей файл розробникові з вкладки «Студія».
/// </summary>
internal sealed partial class LoggerErrorReporter(ILogger<LoggerErrorReporter> logger) : IErrorReporter
{
    public void Report(Exception exception, string operation) => LogFailure(logger, exception, operation);

    [LoggerMessage(EventId = 1000, Level = LogLevel.Error, Message = "Неочікувана помилка: {Operation}")]
    private static partial void LogFailure(ILogger logger, Exception exception, string operation);
}
