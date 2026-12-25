using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Membership.GetMemberNames;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.CancelSession;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Запити до справжньої бази: межі періоду, впорядкування в часі, специфікація в SQL
/// і контрактна перевірка моделі читання проти еталонного обробника.
/// </summary>
public class QueryTests
{
    private static readonly DateTimeOffset Tuesday18 = SqliteApp.Tuesday18;

    [Fact]
    public async Task Schedule_lists_sessions_of_the_period_in_time_order_with_names()
    {
        await using var app = await SqliteApp.StartAsync();
        var studio = await app.StudioAsync();
        await app.SessionAsync(studio, Tuesday18.AddDays(1));
        await app.SessionAsync(studio, Tuesday18);
        await app.SessionAsync(studio, Tuesday18.AddDays(10));

        var result = await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 7)));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(2);
        result.Value[0].Start.ShouldBe(Tuesday18);
        result.Value[0].TrainerName.ShouldBe("Олена Коваль");
        result.Value[0].HallName.ShouldBe("Зал 1");
        result.Value[0].Status.ShouldBe(SessionStatus.Scheduled);
    }

    [Fact]
    public async Task Schedule_boundaries_are_days_in_studio_time()
    {
        await using var app = await SqliteApp.StartAsync();
        await app.SessionAsync(await app.StudioAsync(), new DateTimeOffset(2027, 2, 1, 23, 30, 0, TimeSpan.FromHours(2)));

        var monday = await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 1)));
        var tuesday = await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 2), new DateOnly(2027, 2, 2)));

        // 23:30 за Києвом — це вже 21:30 UTC, але день студії ще понеділок.
        monday.Value.Count.ShouldBe(1);
        tuesday.Value.ShouldBeEmpty();
    }

    [Fact]
    public async Task Sessions_are_ordered_by_instant_even_when_offsets_differ()
    {
        await using var app = await SqliteApp.StartAsync();
        var studio = await app.StudioAsync();
        var secondHall = await app.StudioAsync("Андрій Савчук", "Зал 2");

        // 09:00 за літнім часом (UTC+3) — це 06:00 UTC; 08:30 за зимовим (UTC+2) — 06:30 UTC.
        // За настінним годинником 08:30 раніше, а насправді раніше заняття о 09:00+03:00.
        var summer = new DateTimeOffset(2027, 2, 3, 9, 0, 0, TimeSpan.FromHours(3));
        var winter = new DateTimeOffset(2027, 2, 3, 8, 30, 0, TimeSpan.FromHours(2));
        await app.SessionAsync(secondHall, winter, title: "Пілатес");
        await app.SessionAsync(studio, summer, title: "Йога");

        var titles = await app.ReadAsync(db => db.ClassSessions
            .OrderBy(s => s.Slot.Start)
            .Select(s => s.Title)
            .ToListAsync());

        titles.Select(t => t.Value).ShouldBe(["Йога", "Пілатес"]);
    }

    [Fact]
    public async Task Open_for_booking_specification_becomes_a_where_clause()
    {
        await using var app = await SqliteApp.StartAsync();
        await using var scope = app.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();

        var sql = db.ClassSessions
            .Where(new SessionOpenForBooking(app.Clock.GetUtcNow()).ToExpression())
            .ToQueryString();

        sql.ShouldContain("WHERE");
        sql.ShouldContain("\"IsCancelled\"");
        sql.ShouldContain("\"Start\" >");
    }

    [Fact]
    public async Task Schedule_can_show_only_sessions_open_for_booking()
    {
        await using var app = await SqliteApp.StartAsync();
        var studio = await app.StudioAsync();
        var past = await app.SessionAsync(studio, SqliteApp.Monday9.AddHours(1));
        var cancelled = await app.SessionAsync(studio, Tuesday18);
        var open = await app.SessionAsync(studio, Tuesday18.AddDays(1));
        (await app.SendAsync(new CancelSession(cancelled.Value, "Тренер захворів"))).IsSuccess.ShouldBeTrue();
        app.Clock.Advance(TimeSpan.FromHours(2));

        var all = await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 7)));
        var onlyOpen = await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 7), OnlyOpenForBooking: true));

        all.Value.Select(s => s.Id).ShouldBe([past.Value, cancelled.Value, open.Value]);
        onlyOpen.Value.Select(s => s.Id).ShouldBe([open.Value]);
    }

    /// <summary>
    /// Контрактний тест: модель читання з проєкцією в SQL і еталонний обробник через агрегати
    /// мають давати однаковий результат на тих самих даних. Якщо хтось змінить правило
    /// «запис займає місце» в домені і забуде про проєкцію, тест покаже розбіжність.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Read_model_and_reference_handler_return_the_same_schedule(bool onlyOpen)
    {
        await using var app = await SqliteApp.StartAsync();
        var studio = await app.StudioAsync();
        var soon = await app.SessionAsync(studio, SqliteApp.Monday9.AddHours(1), capacity: 2);
        var full = await app.SessionAsync(studio, Tuesday18, capacity: 2);
        var cancelled = await app.SessionAsync(studio, Tuesday18.AddDays(1));
        await app.SessionAsync(studio, Tuesday18.AddDays(2));

        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        var ihor = await app.MemberAsync("Ігор Мельник", "+380671234567");
        var marta = await app.MemberAsync("Марта Бойко", "+380931234567");
        var petro = await app.MemberAsync("Петро Іваненко", "+380661234567");

        await app.BookAsync(full, olena);
        await app.BookAsync(full, ihor);
        await app.BookAsync(full, marta);
        await app.BookAsync(full, petro);
        (await app.SendAsync(new CancelBooking(full.Value, ihor.Value))).IsSuccess.ShouldBeTrue();

        await app.BookAsync(soon, olena);
        await app.BookAsync(soon, ihor);
        (await app.SendAsync(new CancelSession(cancelled.Value, "Ремонт залу"))).IsSuccess.ShouldBeTrue();
        app.Clock.Advance(TimeSpan.FromMinutes(70));
        (await app.SendAsync(new MarkAttendance(soon.Value, olena.Value))).IsSuccess.ShouldBeTrue();

        var query = new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 7), onlyOpen);
        await using var scope = app.NewScope();
        var reference = await ActivatorUtilities.CreateInstance<GetScheduleHandler>(scope.ServiceProvider).HandleAsync(query);
        var readModel = await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(query);

        readModel.Value.ShouldBe(reference.Value);
        readModel.Value.ShouldNotBeEmpty();
        if (!onlyOpen)
        {
            readModel.Value.Select(s => s.Status).ShouldContain(SessionStatus.InProgress);
            readModel.Value.Select(s => s.Status).ShouldContain(SessionStatus.Cancelled);
        }
    }

    [Fact]
    public async Task Validator_still_guards_the_read_model()
    {
        await using var app = await SqliteApp.StartAsync();

        var result = await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(new DateOnly(2027, 2, 1), new DateOnly(2027, 4, 1)));

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ValidationErrors.Code);
    }

    [Fact]
    public async Task Member_names_are_selected_by_the_database_not_in_memory()
    {
        await using var app = await SqliteApp.StartAsync();
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233", withMembership: false);
        await app.MemberAsync("Ігор Мельник", "+380671234567", withMembership: false);
        var unknown = MemberId.New();

        var names = await app.QueryAsync<GetMemberNames, IReadOnlyDictionary<MemberId, string>>(
            new GetMemberNames([olena, unknown]));

        names.Value.Count.ShouldBe(1);
        names.Value[olena].ShouldBe("Олена Шевчук");

        IReadOnlyCollection<MemberId> ids = [olena, unknown];
        var sql = await app.ReadAsync(db => Task.FromResult(db.Members.Where(m => ids.Contains(m.Id)).ToQueryString()));
        sql.ShouldContain(" IN ");
    }
}
