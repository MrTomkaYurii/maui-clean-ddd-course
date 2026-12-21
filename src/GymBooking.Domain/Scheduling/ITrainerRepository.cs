namespace GymBooking.Domain.Scheduling;

/// <summary>Репозиторій агрегата «Тренер».</summary>
public interface ITrainerRepository
{
    Task<Trainer?> GetByIdAsync(TrainerId id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Trainer>> ListAsync(CancellationToken cancellationToken = default);

    void Add(Trainer trainer);
}
