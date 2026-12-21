using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.AddHall;

/// <summary>Додати зал із граничною місткістю.</summary>
public sealed record AddHall(string Name, int MaxCapacity) : ICommand<HallId>;

public sealed class AddHallHandler(IHallRepository halls, IUnitOfWork unitOfWork)
    : ICommandHandler<AddHall, HallId>
{
    public async Task<Result<HallId>> HandleAsync(AddHall command, CancellationToken cancellationToken = default)
    {
        var name = HallName.Create(command.Name);
        if (name.IsFailure)
        {
            return name.Error;
        }

        var capacity = Capacity.Create(command.MaxCapacity);
        if (capacity.IsFailure)
        {
            return capacity.Error;
        }

        var hall = Hall.Add(name.Value, capacity.Value);
        halls.Add(hall);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return hall.Id;
    }
}
