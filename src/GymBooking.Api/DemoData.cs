using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Common;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.GetStudio;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Api;

/// <summary>Демонстраційна студія для розробки: створюється тими самими командами, що й справжні дані.</summary>
public sealed class DemoData(IDispatcher dispatcher, TimeProvider time)
{
    private static readonly (string Name, string Phone)[] Members =
    [
        ("Олена Шевчук", "+380501112233"), ("Ігор Мельник", "+380671234567"), ("Марта Бойко", "+380931234567"),
        ("Петро Іваненко", "+380661234567"), ("Софія Ткаченко", "+380731112244"), ("Дмитро Лисенко", "+380991112255"),
    ];

    public async Task SeedIfEmptyAsync()
    {
        var studio = await dispatcher.QueryAsync<GetStudio, StudioDto>(new GetStudio());
        if (studio.Value.Trainers.Count > 0 || studio.Value.Halls.Count > 0)
        {
            return;
        }

        var olena = await AddAsync<AddTrainer, TrainerId>(new AddTrainer("Олена Коваль"));
        var andrii = await AddAsync<AddTrainer, TrainerId>(new AddTrainer("Андрій Савчук"));
        var small = await AddAsync<AddHall, HallId>(new AddHall("Малий зал", 10));
        var big = await AddAsync<AddHall, HallId>(new AddHall("Великий зал", 20));

        var today = time.Today();
        var members = new List<Guid>();
        foreach (var (name, phone) in Members)
        {
            var member = await AddAsync<RegisterMember, MemberId>(new RegisterMember(name, phone));
            await AddAsync<PurchaseMembership, MembershipId>(new PurchaseMembership(member.Value, "Стандарт", 8, 30, today));
            members.Add(member.Value);
        }

        for (var day = 1; day <= 7; day++)
        {
            var date = time.StartOfDay(today.AddDays(day));
            var yoga = await AddAsync<ScheduleSession, ClassSessionId>(new ScheduleSession(
                "Ранкова йога", olena.Value, small.Value, date.AddHours(8), TimeSpan.FromHours(1), day == 1 ? 4 : 10));
            await AddAsync<ScheduleSession, ClassSessionId>(new ScheduleSession(
                "Функціональний тренінг", andrii.Value, big.Value, date.AddHours(18), TimeSpan.FromHours(1), 16));

            // Завтрашня йога на чотири місця, а охочих п'ятеро: останній опиниться в черзі.
            foreach (var member in day == 1 ? members.Take(5) : members.Take(day - 1))
            {
                await AddAsync<BookSession, BookingOutcome>(new BookSession(yoga.Value, member));
            }
        }
    }

    private async Task<TResult> AddAsync<TCommand, TResult>(TCommand command)
        where TCommand : ICommand<TResult>
    {
        var result = await dispatcher.SendAsync<TCommand, TResult>(command);
        return result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException($"Демонстраційні дані не пройшли перевірку: {result.Error}");
    }
}
