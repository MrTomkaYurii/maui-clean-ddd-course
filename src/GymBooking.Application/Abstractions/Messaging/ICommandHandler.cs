using GymBooking.Domain.SharedKernel;
using MediatR;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Обробник команди без результату: один сценарій використання. Метод Handle, якого чекає MediatR,
/// реалізовано тут один раз: він передає виклик у HandleAsync. Тому класи сценаріїв
/// не залежать від MediatR напряму і не змінилися, коли бібліотеку підключили.
/// </summary>
public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand, Result>
    where TCommand : ICommand
{
    Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default);

    Task<Result> IRequestHandler<TCommand, Result>.Handle(TCommand request, CancellationToken cancellationToken) =>
        HandleAsync(request, cancellationToken);
}

/// <summary>Обробник команди з результатом.</summary>
public interface ICommandHandler<in TCommand, TResult> : IRequestHandler<TCommand, Result<TResult>>
    where TCommand : ICommand<TResult>
{
    Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);

    Task<Result<TResult>> IRequestHandler<TCommand, Result<TResult>>.Handle(
        TCommand request, CancellationToken cancellationToken) => HandleAsync(request, cancellationToken);
}
