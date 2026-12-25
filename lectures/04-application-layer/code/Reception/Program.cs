using System.Text;
using GymBooking.Application;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Application.Tests.Fakes;
using GymBooking.Domain.Membership;
using GymBooking.Infrastructure;
using GymBooking.Workshop.Step47_Events;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

Console.OutputEncoding = Encoding.UTF8;
var monday = new DateTimeOffset(2027, 1, 18, 8, 0, 0, TimeSpan.FromHours(2));
var clock = new FixedTimeProvider(monday);

// Корінь композиції: шар застосунку справжній, сховище й годинник підставні.
var services = new ServiceCollection();
services.AddSingleton<TimeProvider>(clock);
services.AddSingleton<InMemoryStore>();
services.AddLogging();
services.AddApplication();
services.AddContextIntegration();
services.AddScoped<IClassSessionRepository, InMemoryClassSessionRepository>();
services.AddScoped<ITrainerRepository, InMemoryTrainerRepository>();
services.AddScoped<IHallRepository, InMemoryHallRepository>();
services.AddScoped<IMemberRepository, InMemoryMemberRepository>();
services.AddScoped<IMembershipRepository, InMemoryMembershipRepository>();
services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();
services.AddScoped<IRequestHandler<RecordOverdueNoShows, Result<int>>, RecordOverdueNoShowsHandler>();
using var root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
using var scope = root.CreateScope();
var app = scope.ServiceProvider.GetRequiredService<IDispatcher>();

// Готуємо студію: зал, тренерка, заняття на 12 місць, клієнти.
var hall = Ok(await app.SendAsync<AddHall, HallId>(new AddHall("Мала зала", 12)));
var trainer = Ok(await app.SendAsync<AddTrainer, TrainerId>(new AddTrainer("Марта Гнатюк")));
var pilates = Ok(await app.SendAsync<ScheduleSession, ClassSessionId>(
    new ScheduleSession("Пілатес", trainer.Value, hall.Value, monday.AddHours(4), TimeSpan.FromHours(1), 12)));
for (var i = 1; i <= 11; i++)
{
    await Book(await NewMember($"Клієнт {(char)('А' + i - 1)}", $"+3806700000{i:00}"));
}

Say("ранок, одинадцять місць уже зайнято");
var olena = await NewMember("Олена", "+380670000021", withMembership: false);
var ihor = await NewMember("Ігор", "+380670000022");
var koval = await NewMember("Коваль", "+380670000023");
Show("записуємо Олену", await Book(olena));
Show("записуємо Ігоря", await Book(ihor));
Show("записуємо Коваля", await Book(koval));
await Schedule();

clock.SetNow(monday.AddHours(3));
Say("Ігор телефонує за годину до початку");
var card = Ok(await app.QueryAsync<GetSessionDetails, SessionDetailsDto>(new GetSessionDetails(pilates.Value)));
Console.WriteLine($"  попередження про списання візиту: {(card.CancellationWouldBeLate ? "так" : "ні")}");
Show("скасовуємо запис Ігоря", await app.SendAsync(new CancelBooking(pilates.Value, ihor.Value)));
await Visits("Ігор", ihor);
await Schedule();

clock.SetNow(monday.AddHours(4).AddMinutes(5));
Say("заняття почалося");
Show("відмічаємо Коваля", await app.SendAsync(new MarkAttendance(pilates.Value, koval.Value)));
Show("відмічаємо Коваля ще раз", await app.SendAsync(new MarkAttendance(pilates.Value, koval.Value)));
await Visits("Коваль", koval);

clock.SetNow(monday.AddDays(1).AddHours(5));
Say("минула доба після закінчення, решту ніхто не відмітив");
Console.WriteLine($"  автоматичних неявок: {Ok(await app.SendAsync<RecordOverdueNoShows, int>(new RecordOverdueNoShows()))}");
Console.WriteLine($"  повторний запуск: {Ok(await app.SendAsync<RecordOverdueNoShows, int>(new RecordOverdueNoShows()))}");

async Task<MemberId> NewMember(string name, string phone, bool withMembership = true)
{
    var id = Ok(await app.SendAsync<RegisterMember, MemberId>(new RegisterMember(name, phone)));
    if (withMembership)
    {
        Ok(await app.SendAsync<PurchaseMembership, MembershipId>(
            new PurchaseMembership(id.Value, "Стандарт", 8, 30, new DateOnly(2027, 1, 18))));
    }

    return id;
}

Task<Result<BookingOutcome>> Book(MemberId member) =>
    app.SendAsync<BookSession, BookingOutcome>(new BookSession(pilates.Value, member.Value));

async Task Schedule()
{
    var day = new DateOnly(2027, 1, 18);
    foreach (var row in Ok(await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(new GetSchedule(day, day))))
    {
        Console.WriteLine($"  розклад: {row.Start:HH:mm} {row.Title}, {row.HallName}, зайнято {row.Occupied} з {row.Capacity}, у черзі {row.Waitlisted}");
    }
}

async Task Visits(string name, MemberId id)
{
    var all = Ok(await app.QueryAsync<GetMemberMemberships, IReadOnlyList<MembershipDto>>(new GetMemberMemberships(id.Value)));
    Console.WriteLine($"  {name}: лишилося візитів {all[0].RemainingVisits} з {all[0].TotalVisits}");
}

void Say(string text) => Console.WriteLine($"{clock.Now:dd.MM HH:mm}  {text}");

static void Show(string action, Result result) =>
    Console.WriteLine($"  {action}: {(result.IsFailure ? $"{result.Error.Message} [{result.Error.Code}]" : Describe(result))}");

static string Describe(Result result) => result is Result<BookingOutcome> { Value: BookingOutcome.Waitlisted w }
    ? $"у черзі, місце {w.Position}"
    : "готово";

static T Ok<T>(Result<T> result) => result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error.Message);
