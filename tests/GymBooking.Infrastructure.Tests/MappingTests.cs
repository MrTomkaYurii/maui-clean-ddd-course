using GymBooking.Application.Membership.FreezeMembership;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Чи переживає модель шлях «об'єкт → рядки таблиць → об'єкт». Кожен тест зберігає дані
/// в одній області, а читає в іншій, тобто з нового DbContext і з порожнім трекером змін.
/// </summary>
public class MappingTests
{
    private static readonly DateTimeOffset Tuesday18 = SqliteApp.Tuesday18;

    [Fact]
    public async Task Migrations_create_the_schema_that_matches_the_model()
    {
        await using var app = await SqliteApp.StartAsync();
        await using var scope = app.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();

        (await db.Database.GetAppliedMigrationsAsync()).ShouldNotBeEmpty();
        (await db.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();

        // Хтось змінив конфігурацію і забув створити міграцію — цей рядок упаде.
        db.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    [Fact]
    public async Task Session_is_loaded_whole_with_bookings_and_waitlist_in_queue_order()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), Tuesday18, capacity: 1);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        var ihor = await app.MemberAsync("Ігор Мельник", "+380671234567");
        var marta = await app.MemberAsync("Марта Бойко", "+380931234567");

        await app.BookAsync(session, olena);
        await app.BookAsync(session, ihor);
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        await app.BookAsync(session, marta);

        var loaded = await LoadAsync(app, session);
        loaded.Title.Value.ShouldBe("Йога");
        loaded.Slot.Start.ShouldBe(Tuesday18);
        loaded.Slot.Duration.ShouldBe(TimeSpan.FromHours(1));
        loaded.Capacity.Value.ShouldBe(1);
        loaded.Bookings.ShouldHaveSingleItem().MemberId.ShouldBe(olena);
        loaded.Waitlist.Select(w => w.MemberId).ShouldBe([ihor, marta]);
    }

    [Fact]
    public async Task Promotion_from_the_waitlist_is_saved_as_one_aggregate_change()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), Tuesday18, capacity: 1);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        var ihor = await app.MemberAsync("Ігор Мельник", "+380671234567");
        var marta = await app.MemberAsync("Марта Бойко", "+380931234567");
        await app.BookAsync(session, olena);
        await app.BookAsync(session, ihor);
        await app.BookAsync(session, marta);

        (await app.SendAsync(new CancelBooking(session.Value, olena.Value))).IsSuccess.ShouldBeTrue();

        var loaded = await LoadAsync(app, session);
        loaded.Bookings.Single(b => b.MemberId == olena).Status.ShouldBe(BookingStatus.Cancelled);
        loaded.Bookings.Single(b => b.MemberId == ihor).Status.ShouldBe(BookingStatus.Active);
        loaded.Waitlist.ShouldHaveSingleItem().MemberId.ShouldBe(marta);
        (await app.ReadAsync(db => db.Set<WaitlistEntry>().CountAsync())).ShouldBe(1);
    }

    [Fact]
    public async Task Membership_value_objects_and_consumed_visits_survive_a_round_trip()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "050 111 22 33");
        await app.BookAsync(session, olena);
        app.Clock.Advance(Tuesday18 - SqliteApp.Monday9 + TimeSpan.FromMinutes(70));
        (await app.SendAsync(new MarkAttendance(session.Value, olena.Value))).IsSuccess.ShouldBeTrue();

        var membership = await app.ReadAsync(db => db.Memberships.SingleAsync(m => m.MemberId == olena));
        membership.Plan.Name.ShouldBe("Стандарт");
        membership.Plan.Visits.ShouldBe(10);
        membership.Validity.Start.ShouldBe(new DateOnly(2027, 2, 1));
        membership.Validity.End.ShouldBe(new DateOnly(2027, 3, 2));
        membership.FreezePeriod.ShouldBeNull();
        membership.RemainingVisits.ShouldBe(9);
        membership.ConsumedBookings.Count.ShouldBe(1);

        var member = await app.ReadAsync(db => db.Members.SingleAsync(m => m.Id == olena));
        member.Phone.Value.ShouldBe("+380501112233");
        member.RegisteredAt.ShouldBe(SqliteApp.Monday9);
    }

    [Fact]
    public async Task Optional_freeze_period_is_stored_in_two_nullable_columns()
    {
        await using var app = await SqliteApp.StartAsync();
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        var id = await app.ReadAsync(db => db.Memberships.Select(m => m.Id).SingleAsync());

        var frozen = await app.SendAsync(new FreezeMembership(id.Value, new DateOnly(2027, 2, 10), new DateOnly(2027, 2, 16)));

        frozen.IsSuccess.ShouldBeTrue();
        var membership = await app.ReadAsync(db => db.Memberships.SingleAsync(m => m.MemberId == olena));
        membership.FreezePeriod.ShouldNotBeNull();
        membership.FreezePeriod.Days.ShouldBe(7);
        membership.Validity.End.ShouldBe(new DateOnly(2027, 3, 9));
    }

    private static Task<ClassSession> LoadAsync(SqliteApp app, ClassSessionId id) =>
        app.ReadAsync(async db =>
        {
            var repository = new Persistence.Repositories.EfClassSessionRepository(db);
            return (await repository.GetByIdAsync(id)).ShouldNotBeNull();
        });
}
