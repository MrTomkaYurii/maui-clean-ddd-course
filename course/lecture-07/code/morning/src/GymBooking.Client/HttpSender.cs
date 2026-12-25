using System.Globalization;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Diagnostics.GetFailedEvents;
using GymBooking.Application.Membership.FreezeMembership;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.GetMemberProfile;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.CancelSession;
using GymBooking.Application.Scheduling.DeactivateTrainer;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.GetStudio;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Application.Scheduling.LeaveWaitlist;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Application.Scheduling.RecordNoShow;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Client;

/// <summary>
/// Той самий порт, що й ScopedSender, але сценарій виконує сервер. ViewModel надсилає
/// ту саму команду і не знає, чи пройшла вона коридором процесу, чи півміста.
/// </summary>
public sealed class HttpSender(StudioApiClient api) : ISender
{
    public Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand
    {
        var (method, path, body) = command switch
        {
            CancelBooking c => (HttpMethod.Delete, $"sessions/{c.SessionId}/bookings/{c.MemberId}", null),
            LeaveWaitlist c => (HttpMethod.Delete, $"sessions/{c.SessionId}/waitlist/{c.MemberId}", null),
            CancelSession c => (HttpMethod.Post, $"sessions/{c.SessionId}/cancellation", new { c.Reason }),
            MarkAttendance c => (HttpMethod.Put, Mark(c.SessionId, c.MemberId), new { Attended = true }),
            RecordNoShow c => (HttpMethod.Put, Mark(c.SessionId, c.MemberId), new { Attended = false }),
            FreezeMembership c => (
                HttpMethod.Post, $"memberships/{c.MembershipId}/freeze", new { c.From, c.To }),
            DeactivateTrainer c => (HttpMethod.Post, $"trainers/{c.TrainerId}/deactivation", (object?)null),
            _ => throw NotMapped(command),
        };
        return api.SendAsync(method, path, body, cancellationToken);
    }

    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(
        TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult>
    {
        object answer = command switch
        {
            BookSession c => Map(
                await api.PostAsync<BookingAnswer>(
                    $"sessions/{c.SessionId}/bookings", new { c.MemberId }, cancellationToken), ToOutcome),
            RegisterMember c => Map(
                await CreateAsync("members", new { c.Name, c.Phone }), id => new MemberId(id)),
            PurchaseMembership c => Map(
                await CreateAsync(
                    $"members/{c.MemberId}/memberships",
                    new { c.PlanName, c.Visits, c.DurationDays, c.StartDate, c.StartsBefore }), id => new MembershipId(id)),
            ScheduleSession c => Map(
                await CreateAsync(
                    "sessions",
                    new { c.Title, c.TrainerId, c.HallId, c.Start, DurationMinutes = (int)c.Duration.TotalMinutes, c.Capacity }),
                id => new ClassSessionId(id)),
            AddTrainer c => Map(await CreateAsync("trainers", new { c.Name }), id => new TrainerId(id)),
            AddHall c => Map(await CreateAsync("halls", new { c.Name, c.MaxCapacity }), id => new HallId(id)),
            _ => throw NotMapped(command),
        };
        return (Result<TResult>)answer;

        async Task<Result<Guid>> CreateAsync(string path, object body) =>
            Map(await api.PostAsync<CreatedId>(path, body, cancellationToken), created => created.Id);
    }

    public Task<Result<TResult>> QueryAsync<TQuery, TResult>(
        TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult>
    {
        var path = query switch
        {
            GetSchedule q => $"schedule?from={Date(q.From)}&to={Date(q.To)}&onlyOpen={(q.OnlyOpenForBooking ? "true" : "false")}",
            GetSessionDetails q => $"sessions/{q.SessionId}",
            SearchMembers q => $"members?term={Uri.EscapeDataString(q.Term ?? "")}&limit={q.Limit}",
            GetMemberProfile q => $"members/{q.MemberId}",
            GetMemberMemberships q => $"members/{q.MemberId}/memberships",
            GetFailedEvents q => $"studio/failed-events?limit={q.Limit}",
            GetStudio => "studio",
            GetStudioResources => "studio/resources",
            _ => throw NotMapped(query),
        };
        return api.GetAsync<TResult>(path, cancellationToken);
    }

    private static string Mark(Guid sessionId, Guid memberId) => $"sessions/{sessionId}/attendance/{memberId}";

    /// <summary>Дата в адресі завжди в одному вигляді, хоч якою мовою налаштовано телефон.</summary>
    private static string Date(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // Номер запису лишається на сервері: екранові він не потрібен.
    private static BookingOutcome ToOutcome(BookingAnswer answer) =>
        answer.Status == BookingStatus.Booked
            ? new BookingOutcome.Booked(default)
            : new BookingOutcome.Waitlisted(answer.Position ?? 1);

    private static Result<TOut> Map<TIn, TOut>(Result<TIn> result, Func<TIn, TOut> convert) =>
        result.IsSuccess ? convert(result.Value) : result.Error;

    private static NotSupportedException NotMapped(object message) =>
        new($"Сервер не має маршруту для {message.GetType().Name}.");
}
