using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.GetStudioResources;

/// <summary>
/// Тренери і зали студії для форми «Нове заняття» (лекція 5, розділ 5.11). Неактивні тренери не потрапляють
/// у список: призначити їм заняття домен однаково не дозволить, а показувати недоступний вибір
/// означало б чекати помилку, якої можна уникнути.
/// </summary>
public sealed record GetStudioResources : IQuery<StudioResourcesDto>;

public sealed record TrainerOptionDto(Guid Id, string Name);

public sealed record HallOptionDto(Guid Id, string Name, int MaxCapacity);

public sealed record StudioResourcesDto(IReadOnlyList<TrainerOptionDto> Trainers, IReadOnlyList<HallOptionDto> Halls);

public sealed class GetStudioResourcesHandler(ITrainerRepository trainers, IHallRepository halls)
    : IQueryHandler<GetStudioResources, StudioResourcesDto>
{
    public async Task<Result<StudioResourcesDto>> HandleAsync(
        GetStudioResources query, CancellationToken cancellationToken = default)
    {
        var trainerRows = (await trainers.ListAsync(cancellationToken))
            .Where(t => t.IsActive)
            .Select(t => new TrainerOptionDto(t.Id.Value, t.Name.Value))
            .OrderBy(t => t.Name, StringComparer.CurrentCulture)
            .ToList();
        var hallRows = (await halls.ListAsync(cancellationToken))
            .Select(h => new HallOptionDto(h.Id.Value, h.Name.Value, h.MaxCapacity.Value))
            .OrderBy(h => h.Name, StringComparer.CurrentCulture)
            .ToList();
        return new StudioResourcesDto(trainerRows, hallRows);
    }
}
