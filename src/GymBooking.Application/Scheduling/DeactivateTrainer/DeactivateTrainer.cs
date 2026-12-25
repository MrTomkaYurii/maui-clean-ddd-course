using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.DeactivateTrainer;

/// <summary>
/// Тренер більше не працює в студії (лекція 7, розділ 7.8). Видаляти його не можна: старі заняття
/// посилаються на тренера, а історія відвідувань має лишитися правдивою. Тому тренер
/// лише стає неактивним, і нових занять йому вже не призначають.
/// </summary>
public sealed record DeactivateTrainer(Guid TrainerId) : ICommand;

public sealed class DeactivateTrainerValidator : IValidator<DeactivateTrainer>
{
    public IEnumerable<Error> Validate(DeactivateTrainer request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.TrainerId, "тренера");
    }
}

public sealed class DeactivateTrainerHandler(ITrainerRepository trainers, IUnitOfWork unitOfWork)
    : ICommandHandler<DeactivateTrainer>
{
    public async Task<Result> HandleAsync(DeactivateTrainer command, CancellationToken cancellationToken = default)
    {
        var trainer = await trainers.GetByIdAsync(new TrainerId(command.TrainerId), cancellationToken);
        if (trainer is null)
        {
            return ApplicationErrors.TrainerNotFound;
        }

        // Повторне натискання (наприклад, на двох пристроях рецепції) не є помилкою: результат той самий.
        if (!trainer.IsActive)
        {
            return Result.Success();
        }

        trainer.Deactivate();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
