using GymBooking.Application.Abstractions.Messaging;

namespace GymBooking.Workshop.Step45_Checks;

/// <summary>Ще один декоратор: записує в журнал назву команди та її наслідок.</summary>
public sealed class LoggingCommandHandler<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    Action<string> log) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
    {
        var name = typeof(TCommand).Name;
        log($"{name}: початок");
        var result = await inner.HandleAsync(command, cancellationToken);
        log(result.IsSuccess ? $"{name}: успіх" : $"{name}: відмова {result.Error.Code}");
        return result;
    }
}
