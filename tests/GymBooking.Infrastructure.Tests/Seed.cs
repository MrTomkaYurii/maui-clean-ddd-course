using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Підготовка даних через ті самі команди, якими користуватиметься екран.
/// Так кожен тест заодно перевіряє, що сценарії шару застосунку працюють зі справжньою базою.
/// </summary>
internal static class Seed
{
    public static async Task<(TrainerId Trainer, HallId Hall)> StudioAsync(
        this SqliteApp app, string trainerName = "Олена Коваль", string hallName = "Зал 1")
    {
        var trainer = await app.SendAsync<AddTrainer, TrainerId>(new AddTrainer(trainerName));
        var hall = await app.SendAsync<AddHall, HallId>(new AddHall(hallName, 20));
        return (trainer.Value, hall.Value);
    }

    public static async Task<ClassSessionId> SessionAsync(
        this SqliteApp app, (TrainerId Trainer, HallId Hall) studio, DateTimeOffset start, int capacity = 10, string title = "Йога")
    {
        var result = await app.SendAsync<ScheduleSession, ClassSessionId>(new ScheduleSession(
            title, studio.Trainer.Value, studio.Hall.Value, start, TimeSpan.FromHours(1), capacity));
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.Message : null);
        return result.Value;
    }

    /// <summary>Клієнт з абонементом на 10 візитів, чинним з 1 лютого 2027 року.</summary>
    public static async Task<MemberId> MemberAsync(this SqliteApp app, string name, string phone, bool withMembership = true)
    {
        var member = await app.SendAsync<RegisterMember, MemberId>(new RegisterMember(name, phone));
        member.IsSuccess.ShouldBeTrue(member.IsFailure ? member.Error.Message : null);
        if (withMembership)
        {
            var membership = await app.SendAsync<PurchaseMembership, MembershipId>(new PurchaseMembership(
                member.Value.Value, "Стандарт", 10, 30, new DateOnly(2027, 2, 1)));
            membership.IsSuccess.ShouldBeTrue(membership.IsFailure ? membership.Error.Message : null);
        }

        return member.Value;
    }

    public static async Task<BookingOutcome> BookAsync(this SqliteApp app, ClassSessionId session, MemberId member)
    {
        var result = await app.SendAsync<BookSession, BookingOutcome>(new BookSession(session.Value, member.Value));
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.Message : null);
        return result.Value;
    }
}
