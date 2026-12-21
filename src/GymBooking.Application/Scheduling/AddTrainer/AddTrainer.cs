using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.AddTrainer;

/// <summary>Додати тренера до студії.</summary>
public sealed record AddTrainer(string Name) : ICommand<TrainerId>;

public sealed class AddTrainerHandler(ITrainerRepository trainers, IUnitOfWork unitOfWork)
    : ICommandHandler<AddTrainer, TrainerId>
{
    public async Task<Result<TrainerId>> HandleAsync(AddTrainer command, CancellationToken cancellationToken = default)
    {
        var name = TrainerName.Create(command.Name);
        if (name.IsFailure)
        {
            return name.Error;
        }

        var trainer = Trainer.Add(name.Value);
        trainers.Add(trainer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return trainer.Id;
    }
}
