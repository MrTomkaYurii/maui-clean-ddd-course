using System.Diagnostics;
using GymBooking.Api.Auth;
using GymBooking.Api.Http;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.CancelSession;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.LeaveWaitlist;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Application.Scheduling.RecordNoShow;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Scheduling;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GymBooking.Api.Endpoints;

public sealed record ScheduleSessionRequest(
    string Title, Guid TrainerId, Guid HallId, DateTimeOffset Start, int DurationMinutes, int Capacity);

public sealed record CreatedId(Guid Id);

public sealed record CancelSessionRequest(string Reason);

public sealed record BookingRequest(Guid MemberId);

public enum BookingStatus
{
    Booked,
    Waitlisted,
}

public sealed record BookingResponse(BookingStatus Status, int? Position);

public sealed record AttendanceRequest(bool Attended);

public static class SessionEndpoints
{
    public static void MapSessions(this RouteGroupBuilder api)
    {
        var sessions = api.MapGroup("/sessions").WithTags("Заняття");

        // Дивитися заняття і відмічати прихід може кожен працівник.
        sessions.MapGet("/{id:guid}", GetAsync).WithName("GetSession").WithSummary("Картка заняття");
        sessions.MapPut("/{id:guid}/attendance/{memberId:guid}", MarkAsync)
            .WithSummary("Відмітити прихід або неявку");

        // Решту робить адміністратор.
        var admin = sessions.MapGroup("").RequireAuthorization(StudioRoles.Admin);
        admin.MapPost("", ScheduleAsync).WithSummary("Поставити заняття в розклад");
        admin.MapPost("/{id:guid}/cancellation", CancelAsync).WithSummary("Скасувати заняття");
        admin.MapPost("/{id:guid}/bookings", BookAsync).WithSummary("Записати клієнта");
        admin.MapDelete("/{id:guid}/bookings/{memberId:guid}", CancelBookingAsync)
            .WithSummary("Скасувати запис");
        admin.MapDelete("/{id:guid}/waitlist/{memberId:guid}", LeaveWaitlistAsync)
            .WithSummary("Вийти з черги");
    }

    private static async Task<Results<Ok<SessionDetailsDto>, ProblemHttpResult>> GetAsync(
        Guid id, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.QueryAsync<GetSessionDetails, SessionDetailsDto>(new GetSessionDetails(id), cancellationToken)).ToHttp();

    private static async Task<Results<CreatedAtRoute<CreatedId>, ProblemHttpResult>> ScheduleAsync(
        ScheduleSessionRequest request, IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var command = new ScheduleSession(
            request.Title, request.TrainerId, request.HallId, request.Start,
            TimeSpan.FromMinutes(request.DurationMinutes), request.Capacity);
        var result = await dispatcher.SendAsync<ScheduleSession, ClassSessionId>(command, cancellationToken);
        return result.IsSuccess
            ? TypedResults.CreatedAtRoute(new CreatedId(result.Value.Value), "GetSession", new { id = result.Value.Value })
            : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> CancelAsync(
        Guid id, CancelSessionRequest request, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.SendAsync(new CancelSession(id, request.Reason), cancellationToken)).ToHttp();

    private static async Task<Results<Ok<BookingResponse>, ProblemHttpResult>> BookAsync(
        Guid id, BookingRequest request, IDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(id, request.MemberId), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        return TypedResults.Ok(result.Value switch
        {
            BookingOutcome.Booked => new BookingResponse(BookingStatus.Booked, null),
            BookingOutcome.Waitlisted w => new BookingResponse(BookingStatus.Waitlisted, w.Position),
            _ => throw new UnreachableException(),
        });
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> CancelBookingAsync(
        Guid id, Guid memberId, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.SendAsync(new CancelBooking(id, memberId), cancellationToken)).ToHttp();

    private static async Task<Results<NoContent, ProblemHttpResult>> LeaveWaitlistAsync(
        Guid id, Guid memberId, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (await dispatcher.SendAsync(new LeaveWaitlist(id, memberId), cancellationToken)).ToHttp();

    private static async Task<Results<NoContent, ProblemHttpResult>> MarkAsync(
        Guid id, Guid memberId, AttendanceRequest request, IDispatcher dispatcher, CancellationToken cancellationToken) =>
        (request.Attended
            ? await dispatcher.SendAsync(new MarkAttendance(id, memberId), cancellationToken)
            : await dispatcher.SendAsync(new RecordNoShow(id, memberId), cancellationToken)).ToHttp();
}
