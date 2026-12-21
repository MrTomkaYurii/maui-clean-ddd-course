using GymBooking.Application.Common;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Presentation.Services;

/// <summary>
/// Демонстраційна студія для першого запуску: тренери, зали, клієнти з абонементами і тиждень розкладу.
/// Дані створюються тими самими командами, що й з екранів, тож пройти всі правила домену вони мусять так само.
/// Якщо в базі вже є хоч один тренер або зал, нічого не відбувається.
/// </summary>
public sealed class DemoStudioSeeder(ISender sender, TimeProvider time)
{
    private static readonly (string Name, string Phone)[] DemoMembers =
    [
        ("Олена Шевчук", "+380501112233"),
        ("Ігор Мельник", "+380671234567"),
        ("Марта Бойко", "+380931234567"),
        ("Петро Іваненко", "+380661234567"),
        ("Софія Ткаченко", "+380731112244"),
        ("Дмитро Лисенко", "+380991112255"),
    ];

    public async Task SeedIfEmptyAsync(CancellationToken cancellationToken = default)
    {
        var resources = await sender.QueryAsync<GetStudioResources, StudioResourcesDto>(new GetStudioResources(), cancellationToken);
        if (resources.IsFailure || resources.Value.Trainers.Count > 0 || resources.Value.Halls.Count > 0)
        {
            return;
        }

        var olena = await AddAsync<AddTrainer, TrainerId>(new AddTrainer("Олена Коваль"), cancellationToken);
        var andrii = await AddAsync<AddTrainer, TrainerId>(new AddTrainer("Андрій Савчук"), cancellationToken);
        var iryna = await AddAsync<AddTrainer, TrainerId>(new AddTrainer("Ірина Мороз"), cancellationToken);
        var big = await AddAsync<AddHall, HallId>(new AddHall("Великий зал", 20), cancellationToken);
        var small = await AddAsync<AddHall, HallId>(new AddHall("Малий зал", 10), cancellationToken);

        var today = time.Today();
        var members = new List<Guid>();
        foreach (var (name, phone) in DemoMembers)
        {
            var member = await AddAsync<RegisterMember, MemberId>(new RegisterMember(name, phone), cancellationToken);
            await AddAsync<PurchaseMembership, MembershipId>(
                new PurchaseMembership(member.Value, "Стандарт", 8, 30, today), cancellationToken);
            members.Add(member.Value);
        }

        var tomorrowPilates = Guid.Empty;
        for (var day = 0; day < 7; day++)
        {
            var date = today.AddDays(day);
            var weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var plan = weekend
                ? new[] { ("Йога для початківців", olena, small, new TimeOnly(10, 0), 60, 10), ("Стретчинг", iryna, big, new TimeOnly(12, 0), 60, 16) }
                : new[]
                {
                    ("Ранкова йога", olena, small, new TimeOnly(8, 0), 60, 10),
                    ("Функціональний тренінг", andrii, big, new TimeOnly(18, 0), 60, 16),
                    ("Пілатес", iryna, small, new TimeOnly(19, 30), 60, day == 1 ? 4 : 8),
                };
            foreach (var (title, trainer, hall, at, minutes, capacity) in plan)
            {
                var start = time.StartOfDay(date).Add(at.ToTimeSpan());
                if (start <= time.GetUtcNow())
                {
                    continue;
                }

                var session = await AddAsync<ScheduleSession, ClassSessionId>(
                    new ScheduleSession(title, trainer.Value, hall.Value, start, TimeSpan.FromMinutes(minutes), capacity),
                    cancellationToken);
                if (day == 1 && title == "Пілатес")
                {
                    tomorrowPilates = session.Value;
                }
            }
        }

        // Завтрашній пілатес на 4 місця і 6 охочих: двоє опиняються в листі очікування.
        if (tomorrowPilates != Guid.Empty)
        {
            foreach (var member in members)
            {
                await sender.SendAsync<BookSession, BookingOutcome>(new BookSession(tomorrowPilates, member), cancellationToken);
            }
        }
    }

    private async Task<TResult> AddAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken)
        where TCommand : Application.Abstractions.Messaging.ICommand<TResult>
    {
        var result = await sender.SendAsync<TCommand, TResult>(command, cancellationToken);
        return result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException($"Демонстраційні дані не пройшли перевірку: {result.Error}");
    }
}
