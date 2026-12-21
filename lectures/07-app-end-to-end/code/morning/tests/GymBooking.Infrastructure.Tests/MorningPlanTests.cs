using GymBooking.Application.Errors;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Tests;

/// <summary>Ранковий абонемент на справжній базі: час, збережений як UTC, має повернутися часом студії.</summary>
public sealed class MorningPlanTests
{
    private static readonly DateTimeOffset Tuesday9 = SqliteApp.Monday9.AddDays(1);

    private static async Task<MemberId> MorningMemberAsync(SqliteApp app)
    {
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233", withMembership: false);
        (await app.SendAsync<PurchaseMembership, MembershipId>(new PurchaseMembership(
            olena.Value, "Ранковий", 8, 30, new DateOnly(2027, 2, 1), new TimeOnly(12, 0)))).IsSuccess.ShouldBeTrue();
        return olena;
    }

    [Fact]
    public async Task Session_at_noon_is_refused_after_it_was_read_from_the_database()
    {
        await using var app = await SqliteApp.StartAsync();
        var noon = await app.SessionAsync(await app.StudioAsync(), Tuesday9.AddHours(3));
        var olena = await MorningMemberAsync(app);

        var result = await app.SendAsync<BookSession, BookingOutcome>(new BookSession(noon.Value, olena.Value));

        // Полудень у Києві — це 10:00 UTC. Якби відображення повернуло UTC, заняття вважалося б ранковим.
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ApplicationErrors.OutsidePlanHours);
    }

    [Fact]
    public async Task Slot_comes_back_from_the_database_in_studio_time()
    {
        await using var app = await SqliteApp.StartAsync();
        await app.SessionAsync(await app.StudioAsync(), Tuesday9.AddHours(3));

        var slot = await app.ReadAsync(async db => (await db.ClassSessions.SingleAsync()).Slot);

        slot.StartTime.ShouldBe(new TimeOnly(12, 0));
        slot.Date.ShouldBe(new DateOnly(2027, 2, 2));
    }

    [Fact]
    public async Task Morning_visit_is_booked_marked_and_consumed()
    {
        await using var app = await SqliteApp.StartAsync();
        var morning = await app.SessionAsync(await app.StudioAsync(), Tuesday9);
        var olena = await MorningMemberAsync(app);
        await app.BookAsync(morning, olena);
        app.Clock.Advance(TimeSpan.FromHours(24.5));

        (await app.SendAsync(new MarkAttendance(morning.Value, olena.Value))).IsSuccess.ShouldBeTrue();

        (await app.ReadAsync(db => db.Memberships.SingleAsync())).RemainingVisits.ShouldBe(7);
    }
}
