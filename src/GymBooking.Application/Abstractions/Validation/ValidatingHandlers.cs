using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Validation;

/// <summary>
/// Декоратор (шаблон Decorator): реалізує той самий інтерфейс, що й обробник,
/// виконує всі валідатори команди і викликає справжній обробник лише тоді,
/// коли помилок немає. Обробник про валідацію нічого не знає.
/// </summary>
public sealed class ValidatingCommandHandler<TCommand>(
    ICommandHandler<TCommand> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    public Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
    {
        var errors = validators.SelectMany(v => v.Validate(command)).ToList();
        return errors.Count == 0
            ? inner.HandleAsync(command, cancellationToken)
            : Task.FromResult(Result.Failure(ValidationErrors.Combine(errors)));
    }
}

/// <summary>Той самий декоратор для команд з результатом.</summary>
public sealed class ValidatingCommandHandler<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public Task<Result<TResult>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
    {
        var errors = validators.SelectMany(v => v.Validate(command)).ToList();
        return errors.Count == 0
            ? inner.HandleAsync(command, cancellationToken)
            : Task.FromResult(Result.Failure<TResult>(ValidationErrors.Combine(errors)));
    }
}

/// <summary>Той самий декоратор для запитів.</summary>
public sealed class ValidatingQueryHandler<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
    {
        var errors = validators.SelectMany(v => v.Validate(query)).ToList();
        return errors.Count == 0
            ? inner.HandleAsync(query, cancellationToken)
            : Task.FromResult(Result.Failure<TResult>(ValidationErrors.Combine(errors)));
    }
}
