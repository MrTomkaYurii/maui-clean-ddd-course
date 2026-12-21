namespace GymBooking.Domain.Scheduling;

/// <summary>Репозиторій агрегата «Зал».</summary>
public interface IHallRepository
{
    Task<Hall?> GetByIdAsync(HallId id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Hall>> ListAsync(CancellationToken cancellationToken = default);

    void Add(Hall hall);
}
