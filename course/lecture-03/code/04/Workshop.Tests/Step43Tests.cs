using GymBooking.Workshop.Step42_Ports;
using GymBooking.Workshop.Step43_Question;

namespace GymBooking.Workshop.Tests;

public sealed class Step43Tests
{
    private static readonly DateTimeOffset Noon = TestApp.Monday9.AddHours(3);

    [Fact]
    public async Task Day_is_shown_in_time_order()
    {
        using var app = new TestApp();
        var (trainer, hall) = (app.AddTrainer(), app.AddHall());
        var sessions = new DictionarySessions();
        sessions.Add(app.AddSession(trainer, hall, Noon.AddHours(7)));
        sessions.Add(app.AddSession(trainer, hall, Noon));
        sessions.Add(app.AddSession(trainer, hall, Noon.AddDays(1)));

        var rows = await new GetDayHandler(sessions, app.Clock).HandleAsync(new GetDay(new DateOnly(2027, 2, 1)));

        rows.Select(r => r.Start).ShouldBe([Noon, Noon.AddHours(7)]);
        rows.ShouldAllBe(r => r.Free == 10);
    }

    [Fact]
    public void Aggregate_on_the_screen_opens_a_back_door()
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Noon);

        new LeakyScreen(session, app.Clock).QuickBook(Guid.NewGuid());

        // Місце зайнято, хоча абонемента ніхто не перевірив і нічого не збережено.
        session.OccupiedPlaces.ShouldBe(1);
        app.UnitOfWork.SaveCount.ShouldBe(0);
    }
}
