using GymBooking.Domain.Scheduling;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StorageLab.Tests;

/// <summary>Кожне твердження лекції, яке легко зламати, закріплене тестом.</summary>
public class StorageFacts
{
    private static readonly TextWriter Quiet = TextWriter.Null;

    [Fact]
    public void Domain_hall_cannot_be_saved_without_converters()
    {
        using var file = new TempDatabase();
        using var db = new NaiveHallContext(file.Options<NaiveHallContext>());

        Should.Throw<InvalidOperationException>(() => db.Database.EnsureCreated());
    }

    [Fact]
    public void Domain_hall_survives_a_round_trip_with_converters()
    {
        using var file = new TempDatabase();
        var hall = Step2.SmallHall();
        using (var db = new HallContext(file.Options<HallContext>()))
        {
            db.Database.EnsureCreated();
            db.Halls.Add(hall);
            db.SaveChanges();
        }

        using var read = new HallContext(file.Options<HallContext>());
        var loaded = read.Halls.Single();
        loaded.ShouldNotBeSameAs(hall);
        loaded.Id.ShouldBe(hall.Id);
        loaded.Name.ShouldBe(hall.Name);
        loaded.MaxCapacity.ShouldBe(hall.MaxCapacity);
    }

    [Fact]
    public void Hand_made_store_and_ef_read_the_same_row()
    {
        using var file = new TempDatabase();
        var halls = new HandMadeHalls(file.ConnectionString);
        halls.CreateTable();
        halls.Add(Step2.SmallHall());

        halls.List().ShouldHaveSingleItem().Name.ShouldBe("Мала зала");
    }

    [Fact]
    public void Text_time_cannot_be_compared_in_sql() =>
        Step3.Try<TextTimeContext>(Quiet, "", o => new TextTimeContext(o)).Order.ShouldContain("InvalidOperationException");

    [Fact]
    public void Binary_time_is_ordered_by_the_wall_clock() =>
        Step3.Try<BinaryTimeContext>(Quiet, "", o => new BinaryTimeContext(o)).Order.ShouldBe("пізніше, раніше");

    [Fact]
    public void Utc_ticks_keep_the_order_but_move_the_date_of_a_night_session()
    {
        var result = Step3.Try<UtcTimeContext>(Quiet, "", o => new UtcTimeContext(o));

        result.Order.ShouldBe("раніше, пізніше");
        result.Midnight.ShouldEndWith("Date = 2026-12-31");
    }

    [Fact]
    public void Studio_ticks_keep_both_the_order_and_the_date()
    {
        var result = Step3.Try<StudioTimeContext>(Quiet, "", o => new StudioTimeContext(o));

        result.Order.ShouldBe("раніше, пізніше");
        result.Midnight.ShouldEndWith("Date = 2027-01-01");
    }

    [Fact]
    public void EnsureCreated_does_not_upgrade_an_existing_file()
    {
        using var file = new TempDatabase();

        Step5.UpgradeWithEnsureCreated(file).ShouldContain("no such column");
    }

    [Theory]
    [InlineData(false, 10)]   // подія загинула: Олена займалася безкоштовно
    [InlineData(true, 9)]
    public async Task Visit_is_consumed_after_a_power_cut_only_with_the_outbox(bool withOutbox, int visitsLeft) =>
        (await Step7.PlayAsync(Quiet, withOutbox)).ShouldBe(visitsLeft);

    [Theory]
    [InlineData(false, 2)]    // два записи на одне місце
    [InlineData(true, 1)]
    public async Task Only_the_version_of_the_whole_aggregate_stops_overbooking(bool wholeAggregate, int saved) =>
        (await Step8.RaceAsync(Quiet, wholeAggregate)).ShouldBe(saved);

    [Fact]
    public async Task Forgotten_Include_makes_a_full_class_look_empty()
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        var session = await app.SessionAsync(capacity: 1);
        await app.BookAsync(session, await app.MemberAsync("Олена Шевчук", 1));

        (await Step4.TryToBookTheSecondAsync(app, db => db.ClassSessions)).ShouldContain("Booked");
        (await Step4.TryToBookTheSecondAsync(app, db => db.ClassSessions.Include(s => s.Bookings))).ShouldContain("Waitlisted");
    }

    [Fact]
    public async Task Database_guards_links_inside_a_context_but_not_between_contexts()
    {
        using var output = new StringWriter();
        await Step4c.RunAsync(output);
        var text = output.ToString();

        text.Split("FOREIGN KEY constraint failed").Length.ShouldBe(3);   // тренер і зал
        text.ShouldContain("записати невідомого клієнта");
        text.ShouldContain("записів після видалення заняття:     0");
    }

    [Fact]
    public async Task Parallel_registration_with_the_same_phone_is_stopped_by_the_unique_index()
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();

        var conflict = await Step8b.InParallelAsync(app);

        conflict.InnerException!.InnerException.ShouldBeOfType<SqliteException>().SqliteExtendedErrorCode.ShouldBe(2067);
    }

    [Fact]
    public async Task Two_specifications_become_one_where_clause()
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        var both = new SessionOpenForBooking(LabApp.Monday8).And(new SessionStartsBefore(LabApp.Monday8.AddHours(6)));

        var sql = await app.ReadAsync(db => Task.FromResult(db.ClassSessions.Where(both.ToExpression()).ToQueryString()));

        sql.Split("WHERE").Length.ShouldBe(2);
        sql.ShouldContain("IsCancelled");
        sql.ShouldContain("\"Start\" <");
    }

    [Fact]
    public async Task Glued_expression_with_two_parameters_cannot_be_translated()
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();

        (await Step9b.NaiveAndAsync(app)).ShouldStartWith("InvalidOperationException");
    }
}
