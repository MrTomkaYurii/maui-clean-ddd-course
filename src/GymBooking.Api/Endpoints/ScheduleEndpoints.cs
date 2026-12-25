using GymBooking.Api.Http;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Scheduling.GetSchedule;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GymBooking.Api.Endpoints;

public static class ScheduleEndpoints
{
    public static void MapSchedule(this RouteGroupBuilder api) =>
        api.MapGet("/schedule", GetScheduleAsync)
            .WithTags("Розклад")
            .WithSummary("Заняття за період");

    private static async Task<Results<Ok<IReadOnlyList<SessionSummaryDto>>, ProblemHttpResult>>
        GetScheduleAsync(
            DateOnly from, DateOnly to, IDispatcher dispatcher,
            CancellationToken cancellationToken, bool onlyOpen = false)
    {
        var result = await dispatcher.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(from, to, onlyOpen), cancellationToken);
        return result.ToHttp();
    }
}
