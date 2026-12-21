using GymBooking.Workshop.Step41_Button;

namespace GymBooking.Workshop.Tests;

public sealed class Step41Tests
{
    private static readonly DateTimeOffset Noon = TestApp.Monday9.AddHours(3);

    [Fact]
    public void Card_refuses_a_member_without_a_membership()
    {
        using var app = new TestApp();
        var (studio, session) = StudioWithSession(app);
        var card = new SessionCardBefore(studio, app.Clock);

        card.Book(session.Id.Value, Guid.NewGuid());

        card.Message.ShouldBe("У клієнта немає чинного абонемента на дату заняття.");
        session.OccupiedPlaces.ShouldBe(0);
    }

    [Fact]
    public void Second_screen_forgot_the_membership_rule()
    {
        using var app = new TestApp();
        var (studio, session) = StudioWithSession(app);
        var search = new PhoneSearchBefore(studio, app.Clock);

        search.Book(session.Id.Value, Guid.NewGuid());

        // Так бути не повинно: клієнт без абонемента зайняв місце.
        search.Message.ShouldBe("Готово.");
        session.OccupiedPlaces.ShouldBe(1);
    }

    [Fact]
    public void Scenario_gives_every_screen_the_same_answer()
    {
        using var app = new TestApp();
        var (studio, session) = StudioWithSession(app);
        var handler = new BookSessionHandler(studio, app.Clock);

        var result = handler.Handle(session.Id.Value, Guid.NewGuid());

        result.ShouldFailWith("BR-07");
        session.OccupiedPlaces.ShouldBe(0);
    }

    private static (Studio, ClassSession) StudioWithSession(TestApp app)
    {
        var studio = new Studio();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Noon);
        studio.Sessions.Add(session);
        return (studio, session);
    }
}
