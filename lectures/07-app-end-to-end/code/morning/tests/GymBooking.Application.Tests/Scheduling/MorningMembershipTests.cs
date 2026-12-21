using GymBooking.Application.Errors;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests.Scheduling;

/// <summary>Ранковий абонемент крізь межу контекстів: Розклад питає про дату й годину.</summary>
public sealed class MorningMembershipTests
{
    private static readonly DateTimeOffset Tuesday = TestApp.Monday9.AddDays(1);

    private static async Task<Result<BookingOutcome>> BookAt(DateTimeOffset start)
    {
        using var app = new TestApp();
        var session = app.AddSession(app.AddTrainer(), app.AddHall(), start);
        var member = app.AddMember();
        (await app.Dispatcher.SendAsync<PurchaseMembership, MembershipId>(new PurchaseMembership(
            member.Id.Value, "Ранковий", 8, 30, new DateOnly(2027, 2, 1), new TimeOnly(12, 0)))).ShouldSucceed();

        return await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(
            new BookSession(session.Id.Value, member.Id.Value));
    }

    [Fact]
    public async Task Morning_membership_books_a_morning_session()
    {
        (await BookAt(Tuesday)).ShouldSucceed();
    }

    [Fact]
    public async Task Morning_membership_does_not_book_a_session_at_noon()
    {
        (await BookAt(Tuesday.AddHours(3))).Error.ShouldBe(ApplicationErrors.OutsidePlanHours);
    }
}
