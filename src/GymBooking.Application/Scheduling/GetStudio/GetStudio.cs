using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.GetStudio;

/// <summary>
/// Усі тренери і зали для вкладки «Студія» (лекція 7, розділ 7.8). На відміну від <see cref="GetStudioResources.GetStudioResources"/>,
/// тут потрібні й неактивні тренери: власник має бачити, хто вже не працює.
/// </summary>
public sealed record GetStudio : IQuery<StudioDto>;

public sealed record StudioTrainerDto(Guid Id, string Name, bool IsActive);

public sealed record StudioDto(IReadOnlyList<StudioTrainerDto> Trainers, IReadOnlyList<HallOptionDto> Halls);

public sealed class GetStudioHandler(ITrainerRepository trainers, IHallRepository halls)
    : IQueryHandler<GetStudio, StudioDto>
{
    public async Task<Result<StudioDto>> HandleAsync(GetStudio query, CancellationToken cancellationToken = default)
    {
        // Спершу ті, хто працює: саме з ними власник має справу щодня.
        var trainerRows = (await trainers.ListAsync(cancellationToken))
            .OrderByDescending(t => t.IsActive)
            .ThenBy(t => t.Name.Value, StringComparer.CurrentCulture)
            .Select(t => new StudioTrainerDto(t.Id.Value, t.Name.Value, t.IsActive))
            .ToList();
        var hallRows = (await halls.ListAsync(cancellationToken))
            .OrderBy(h => h.Name.Value, StringComparer.CurrentCulture)
            .Select(h => new HallOptionDto(h.Id.Value, h.Name.Value, h.MaxCapacity.Value))
            .ToList();
        return new StudioDto(trainerRows, hallRows);
    }
}
