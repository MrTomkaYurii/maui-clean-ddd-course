using GymBooking.Application.Tests.Fakes;
using GymBooking.Workshop.Step42_Ports;
using NetArchTest.Rules;

namespace GymBooking.Workshop.Tests;

public sealed class Step42Tests
{
    private static readonly DateTimeOffset Noon = TestApp.Monday9.AddHours(3);

    [Fact]
    public async Task Booking_is_saved_once()
    {
        using var app = new TestApp();
        var (handler, unitOfWork, session, member) = Arrange(app);

        var result = await handler.HandleAsync(session.Id.Value, member.Value);

        result.ShouldSucceed();
        unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Refused_booking_is_not_saved()
    {
        using var app = new TestApp();
        var (handler, unitOfWork, session, member) = Arrange(app);
        await handler.HandleAsync(session.Id.Value, member.Value);

        var again = await handler.HandleAsync(session.Id.Value, member.Value);

        again.ShouldFailWith("BR-02");
        unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public void This_handler_crosses_the_context_border()
    {
        var result = Types.InAssembly(typeof(BookSessionHandler).Assembly)
            .That().ResideInNamespace("GymBooking.Workshop.Step42_Ports")
            .ShouldNot().HaveDependencyOn("GymBooking.Domain.Membership")
            .GetResult();

        // Навмисно: саме цю ваду виправляє крок 4.6.
        result.FailingTypeNames.ShouldBe(["GymBooking.Workshop.Step42_Ports.BookSessionHandler"]);
    }

    private static (BookSessionHandler, CountingUnitOfWork, ClassSession, MemberId) Arrange(TestApp app)
    {
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), Noon);
        var member = app.AddMember();
        app.AddMembership(member);
        var sessions = new DictionarySessions();
        sessions.Add(session);
        var unitOfWork = new CountingUnitOfWork();
        var handler = new BookSessionHandler(
            sessions, new InMemoryMembershipRepository(app.Store), unitOfWork, app.Clock);
        return (handler, unitOfWork, session, member.Id);
    }
}
