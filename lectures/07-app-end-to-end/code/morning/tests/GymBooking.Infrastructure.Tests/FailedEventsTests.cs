using GymBooking.Application.Diagnostics.GetFailedEvents;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Tests;

/// <summary>Візит відмічено, а списати нема з чого: про це має дізнатися людина, а не лише журнал.</summary>
public sealed class FailedEventsTests
{
    [Fact]
    public async Task Visit_that_could_not_be_consumed_is_listed_for_a_human()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        await app.BookAsync(session, olena);
        await using (var scope = app.NewScope())
        {
            await scope.ServiceProvider.GetRequiredService<GymBookingDbContext>().Memberships.ExecuteDeleteAsync();
        }

        app.Clock.Advance(SqliteApp.Tuesday18 - SqliteApp.Monday9 + TimeSpan.FromMinutes(70));
        (await app.SendAsync(new MarkAttendance(session.Value, olena.Value))).IsSuccess.ShouldBeTrue();

        var failed = await app.QueryAsync<GetFailedEvents, IReadOnlyList<FailedEventDto>>(new GetFailedEvents());

        var row = failed.Value.ShouldHaveSingleItem();
        row.EventType.ShouldBe("AttendanceMarked");
        row.WillRetry.ShouldBeFalse();
        row.Error.ShouldNotContain("Шевчук");
    }

    [Fact]
    public async Task Healthy_studio_has_an_empty_list()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        await app.BookAsync(session, await app.MemberAsync("Олена Шевчук", "+380501112233"));

        (await app.QueryAsync<GetFailedEvents, IReadOnlyList<FailedEventDto>>(new GetFailedEvents())).Value.ShouldBeEmpty();
    }
}
