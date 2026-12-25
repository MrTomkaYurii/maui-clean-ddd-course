using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Errors;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.AddHall;

/// <summary>
/// Додати зал із граничною місткістю. Назва залу унікальна: інакше у формі «Нове заняття»
/// стоять два однакові рядки, і обрати правильний неможливо.
/// </summary>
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

        // Перевірка до збереження дає зрозуміле повідомлення. Унікальний індекс у базі лишається
        // страховкою на випадок двох одночасних додавань (лекція 2, розділ 2.12). Поки демодані створювали
        // зали самі, цієї перевірки бракувало непомітно; вкладка «Студія» її виявила (лекція 7, розділ 7.8).
        var existing = await halls.ListAsync(cancellationToken);
        if (existing.Any(h => string.Equals(h.Name.Value, name.Value.Value, StringComparison.OrdinalIgnoreCase)))
        {
            return ApplicationErrors.HallNameTaken;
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
