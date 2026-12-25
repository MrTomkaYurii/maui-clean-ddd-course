using System.Diagnostics;
using GymBooking.Domain.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace GymBooking.Application.Abstractions.Behaviors;

/// <summary>
/// Зовнішня поведінка конвеєра: записує назву повідомлення, підсумок і тривалість.
/// Вміст повідомлення навмисно не потрапляє в журнал: у ньому є імена й телефони (лекція 7, розділ 7.8).
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        var started = Stopwatch.GetTimestamp();
        var response = await next(cancellationToken);
        var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

        if (response.IsSuccess)
        {
            logger.RequestSucceeded(typeof(TRequest).Name, elapsed);
        }
        else
        {
            logger.RequestRejected(typeof(TRequest).Name, response.Error.Code, elapsed);
        }

        return response;
    }
}

internal static partial class RequestLog
{
    [LoggerMessage(EventId = 100, Level = LogLevel.Debug, Message = "{Request}: успіх за {Elapsed:F1} мс")]
    public static partial void RequestSucceeded(this ILogger logger, string request, double elapsed);

    [LoggerMessage(EventId = 101, Level = LogLevel.Information, Message = "{Request}: відмова {Code} за {Elapsed:F1} мс")]
    public static partial void RequestRejected(this ILogger logger, string request, string code, double elapsed);
}
