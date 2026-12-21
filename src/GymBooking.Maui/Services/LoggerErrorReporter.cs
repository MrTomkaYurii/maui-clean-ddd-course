using GymBooking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GymBooking.Maui.Services;

/// <summary>
/// Звіт про неочікувані помилки. Поки що лише журнал; у лекції 7 сюди додається
/// збір звітів про збої з пристроїв.
/// </summary>
internal sealed partial class LoggerErrorReporter(ILogger<LoggerErrorReporter> logger) : IErrorReporter
{
    public void Report(Exception exception, string operation) => LogFailure(logger, exception, operation);

    [LoggerMessage(EventId = 1000, Level = LogLevel.Error, Message = "Неочікувана помилка: {Operation}")]
    private static partial void LogFailure(ILogger logger, Exception exception, string operation);
}
