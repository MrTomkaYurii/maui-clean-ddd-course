using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.SharedKernel;
using MediatR;

namespace GymBooking.Application.Abstractions.Behaviors;

/// <summary>
/// Централізована валідація: одна поведінка конвеєра MediatR для всіх команд і запитів.
/// Вона виконує всі валідатори повідомлення і викликає обробник лише тоді, коли помилок немає.
/// Обробник про валідацію нічого не знає, а забути про неї в новому сценарії неможливо.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result, IFailable<TResponse>
{
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        var errors = validators.SelectMany(v => v.Validate(request)).ToList();
        return errors.Count == 0
            ? next(cancellationToken)
            : Task.FromResult(TResponse.Fail(ValidationErrors.Combine(errors)));
    }
}
