using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>Обробник команди без результату: один сценарій використання.</summary>
public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}

/// <summary>Обробник команди з результатом.</summary>
public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}
