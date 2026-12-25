using GymBooking.Api.Auth;
using GymBooking.Api.Http;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Diagnostics.GetFailedEvents;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.DeactivateTrainer;
using GymBooking.Application.Scheduling.GetStudio;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Domain.Scheduling;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GymBooking.Api.Endpoints;

public sealed record AddTrainerRequest(string Name);

public sealed record AddHallRequest(string Name, int MaxCapacity);

public static class StudioEndpoints
{
    public static void MapStudio(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("").RequireAuthorization(StudioRoles.Admin).WithTags("Студія");
        admin.MapGet("/studio", GetStudioAsync).WithSummary("Усі тренери й зали");
        admin.MapGet("/studio/resources", GetResourcesAsync).WithSummary("Кого і де можна поставити в розклад");
        admin.MapGet("/studio/failed-events", GetFailedEventsAsync).WithSummary("Що потребує рішення людини");
        admin.MapPost("/trainers", AddTrainerAsync).WithSummary("Додати тренера");
        admin.MapPost("/trainers/{id:guid}/deactivation", DeactivateAsync).WithSummary("Тренер більше не працює");
        admin.MapPost("/halls", AddHallAsync).WithSummary("Додати зал");
    }

    private static async Task<Results<Ok<StudioDto>, ProblemHttpResult>> GetStudioAsync(
        IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.QueryAsync<GetStudio, StudioDto>(new GetStudio(), cancellationToken)).ToHttp();

    private static async Task<Results<Ok<StudioResourcesDto>, ProblemHttpResult>> GetResourcesAsync(
        IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.QueryAsync<GetStudioResources, StudioResourcesDto>(
            new GetStudioResources(), cancellationToken)).ToHttp();

    private static async Task<Results<Ok<IReadOnlyList<FailedEventDto>>, ProblemHttpResult>> GetFailedEventsAsync(
        IDispatcher dispatcher, CancellationToken cancellationToken, int limit = 50) =>
        (await dispatcher.QueryAsync<GetFailedEvents, IReadOnlyList<FailedEventDto>>(
            new GetFailedEvents(limit), cancellationToken)).ToHttp();

    private static async Task<Results<Ok<CreatedId>, ProblemHttpResult>> AddTrainerAsync(
        AddTrainerRequest request, IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync<AddTrainer, TrainerId>(new AddTrainer(request.Name), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(new CreatedId(result.Value.Value)) : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeactivateAsync(
        Guid id, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.SendAsync(new DeactivateTrainer(id), cancellationToken)).ToHttp();

    private static async Task<Results<Ok<CreatedId>, ProblemHttpResult>> AddHallAsync(
        AddHallRequest request, IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync<AddHall, HallId>(
            new AddHall(request.Name, request.MaxCapacity), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(new CreatedId(result.Value.Value)) : result.Error.ToProblem();
    }
}
