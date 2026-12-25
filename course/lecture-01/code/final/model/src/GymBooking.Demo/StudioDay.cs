using GymBooking.Domain.Integration;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;
using MembershipModel = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Demo;

/// <summary>Один понеділок студії на готовій моделі: без екрана, бази й мережі.</summary>
public sealed class StudioDay(Action<string> print)
{
    private static readonly TimeSpan Winter = TimeSpan.FromHours(2);
    private static readonly DateTimeOffset Friday = new(2027, 1, 15, 10, 0, 0, Winter);
    private static readonly DateTimeOffset MondayNoon = new(2027, 1, 18, 12, 0, 0, Winter);

    private readonly Dictionary<MemberId, string> _names = [];
    private readonly Dictionary<MemberId, MembershipModel> _memberships = [];

    public void Run()
    {
        var irina = Trainer.Add(TrainerName.Create("Ірина Мельник").Value);
        var smallHall = Hall.Add(HallName.Create("Мала зала").Value, Capacity.Create(12).Value);
        var pilates = ClassSession.Schedule(
            SessionTitle.Create("Пілатес").Value, irina, smallHall,
            TimeSlot.Create(MondayNoon, TimeSpan.FromMinutes(60)).Value,
            Capacity.Create(12).Value, Friday).Value;
        print($"Заплановано: {pilates.Title}, {pilates.Slot.Start:dd.MM HH:mm}, місць {pilates.Capacity}");

        print("");
        print("П'ятниця. Записуються тринадцятеро");
        string[] names =
        [
            "Коваль", "Ігор", "Марія", "Софія", "Андрій", "Ліна", "Павло",
            "Ніна", "Остап", "Роман", "Юлія", "Тарас", "Олена",
        ];
        var gateway = new MembershipGateway(_memberships.Values);
        foreach (var name in names)
        {
            var member = SellMembership(name);
            if (gateway.CanAttend(member, pilates.Date))
            {
                Book(pilates, member, Friday);
            }
        }

        print("");
        print("Понеділок, 11:00. Коваль скасовує за годину до початку");
        var koval = _names.First(n => n.Value == "Коваль").Key;
        pilates.CancelBooking(koval, MondayNoon.AddHours(-1));
        Deliver(pilates);

        print("");
        print("12:05. Адміністратор відмічає Олену, і повідомлення випадково приходить двічі");
        var olena = _names.First(n => n.Value == "Олена").Key;
        pilates.MarkAttendance(olena, MondayNoon.AddMinutes(5));
        var twice = pilates.DomainEvents.Concat(pilates.DomainEvents).ToList();
        pilates.ClearDomainEvents();
        twice.ForEach(React);

        print("");
        print("Спроби, яких модель не приймає");
        print($"  місткість 0:            {Capacity.Create(0).Error}");
        print($"  ще один запис Олени:    {pilates.Book(olena, MondayNoon.AddMinutes(6)).Error}");
        var clash = TimeSlot.Create(MondayNoon.AddMinutes(30), TimeSpan.FromMinutes(60)).Value;
        print($"  Ірина о 12:30 деінде:   {ScheduleConflictChecker.EnsureNoConflicts(irina.Id, HallId.New(), clash, [pilates]).Error}");
    }

    private MemberId SellMembership(string name)
    {
        var phone = PhoneNumber.Create($"067 100 00 {_names.Count + 1:00}").Value;
        var member = Member.Register(PersonName.Create(name).Value, phone, Friday);
        _names[member.Id] = name;
        _memberships[member.Id] = MembershipModel.Purchase(
            member.Id, MembershipPlan.Limited("8 занять", 8, 30).Value, new DateOnly(2027, 1, 15));
        return member.Id;
    }

    private void Book(ClassSession session, MemberId member, DateTimeOffset now)
    {
        var result = session.Book(member, now);
        print(result.IsFailure
            ? $"  {_names[member]}: {result.Error}"
            : result.Value switch
            {
                BookingOutcome.Booked => $"  {_names[member]}: записано, вільно {session.FreePlaces}",
                BookingOutcome.Waitlisted w => $"  {_names[member]}: місць немає, у черзі {w.Position}",
                _ => throw new InvalidOperationException("Невідомий результат запису."),
            });
        session.ClearDomainEvents();
    }

    private void Deliver(ClassSession session)
    {
        var events = session.DomainEvents.ToList();
        session.ClearDomainEvents();
        events.ForEach(React);
    }

    /// <summary>Політики студії: що робити, коли в Розкладі щось сталося.</summary>
    private void React(IDomainEvent happened)
    {
        switch (happened)
        {
            case LateCancellationRecorded e:
                print($"  подія: пізнє скасування, {_names[e.MemberId]}");
                ConsumeVisit(e.MemberId, e.BookingId, e.SessionDate);
                break;
            case AttendanceMarked e:
                print($"  подія: відвідування, {_names[e.MemberId]}");
                ConsumeVisit(e.MemberId, e.BookingId, e.SessionDate);
                break;
            case WaitlistPromoted e:
                print($"  подія: місце з черги отримує {_names[e.MemberId]}");
                break;
        }
    }

    private void ConsumeVisit(MemberId member, BookingId booking, DateOnly date)
    {
        var membership = _memberships[member];
        var consumed = membership.ConsumeVisit(booking.Value, date);
        print(consumed.IsFailure
            ? $"  абонемент: {consumed.Error}"
            : consumed.Value
                ? $"  абонемент: візит списано, лишилося {membership.RemainingVisits}"
                : $"  абонемент: цей візит уже списано, лишилося {membership.RemainingVisits}");
    }
}
