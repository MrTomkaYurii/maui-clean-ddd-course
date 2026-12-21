using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.ScheduleSession;

/// <summary>
/// Запланувати заняття. Команда несе примітиви, як їх ввів адміністратор:
/// value objects з них створює обробник, бо саме він знає, як повідомити про помилку.
/// </summary>
public sealed record ScheduleSession(
    string Title,
    Guid TrainerId,
    Guid HallId,
    DateTimeOffset Start,
    TimeSpan Duration,
    int Capacity) : ICommand<ClassSessionId>;

public sealed class ScheduleSessionValidator : IValidator<ScheduleSession>
{
    public IEnumerable<Error> Validate(ScheduleSession request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.TrainerId, "тренера")
            .Concat(ValidationErrors.RequireId(request.HallId, "зал"))
            .Concat(request.Start == default
                ? [new Error(ValidationErrors.Code, "Не вказано час початку.")]
                : []);
    }
}

/// <summary>
/// Сценарій із рисунка 3.16: зібрати дані, перевірити конфлікти доменним сервісом,
/// створити агрегат фабрикою, зберегти. Обробник координує, але не приймає бізнес-рішень.
/// </summary>
public sealed class ScheduleSessionHandler(
    IClassSessionRepository sessions,
    ITrainerRepository trainers,
    IHallRepository halls,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<ScheduleSession, ClassSessionId>
{
    public async Task<Result<ClassSessionId>> HandleAsync(
        ScheduleSession command, CancellationToken cancellationToken = default)
    {
        var title = SessionTitle.Create(command.Title);
        if (title.IsFailure)
        {
            return title.Error;
        }

        var slot = TimeSlot.Create(command.Start, command.Duration);
        if (slot.IsFailure)
        {
            return slot.Error;
        }

        var capacity = Capacity.Create(command.Capacity);
        if (capacity.IsFailure)
        {
            return capacity.Error;
        }

        var trainer = await trainers.GetByIdAsync(new TrainerId(command.TrainerId), cancellationToken);
        if (trainer is null)
        {
            return ApplicationErrors.TrainerNotFound;
        }

        var hall = await halls.GetByIdAsync(new HallId(command.HallId), cancellationToken);
        if (hall is null)
        {
            return ApplicationErrors.HallNotFound;
        }

        // Перетнутися з новим слотом може лише заняття, що почалося не раніше ніж
        // за найбільшу тривалість до його початку і до його кінця.
        var candidates = await sessions.ListStartingBetweenAsync(
            slot.Value.Start - TimeSlot.MaxDuration, slot.Value.End, cancellationToken);

        var noConflicts = ScheduleConflictChecker.EnsureNoConflicts(trainer.Id, hall.Id, slot.Value, candidates);
        if (noConflicts.IsFailure)
        {
            return noConflicts.Error;
        }

        var session = ClassSession.Schedule(title.Value, trainer, hall, slot.Value, capacity.Value, time.GetUtcNow());
        if (session.IsFailure)
        {
            return session.Error;
        }

        sessions.Add(session.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return session.Value.Id;
    }
}
