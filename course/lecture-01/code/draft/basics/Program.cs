Console.OutputEncoding = System.Text.Encoding.UTF8;

Console.WriteLine("1.2 Дві мови, одна поведінка");
var technical = new Basics.Step12.DataManager();
var studio = new Basics.Step12.BookingBook();
for (var member = 1; member <= 12; member++)
{
    technical.SaveData(1, member, 1);
    studio.BookSession(1, member);
}

Check(!technical.SaveData(1, 13, 1) && !studio.BookSession(1, 13), "тринадцятому відмовили обидва");

Console.WriteLine("1.5 Переведення «потім»");
var delayed = new Basics.Step15.SessionWithDelay(1);
delayed.Book("Олена");
delayed.Book("Ігор");            // перший у черзі
delayed.Cancel("Олена");
delayed.Book("Коваль");          // подзвонила за хвилину
delayed.PromoteFromWaitlist();   // запізно
Check(delayed.Booked[0] == "Коваль", "місце дісталося Коваль, Ігор досі чекає");

Console.WriteLine("1.6 Один клас на всіх");
var member1 = new Basics.Step16.Member { VisitsLeft = 5, WasLateCancelled = true };
Check(!member1.IsActive, "клієнт із п'ятьма візитами «неактивний», бо колись пізно скасував");

Console.WriteLine("1.7 Межа посеред правила");
var session = new Basics.Step17.Session(1);
var waitlist = new Basics.Step17.WaitlistService();
session.Booked.Add("Олена");
waitlist.Join("Ігор");
session.Booked.Remove("Олена");
if (session.HasFreePlace) { session.Booked.Add("Коваль"); }  // встигла раніше за повідомлення
waitlist.OnBookingCancelled(session);
Check(session.Booked[0] == "Коваль", "повідомлення спізнилося, черги знову не дотримано");

Console.WriteLine("1.8 Чужа сутність у Розкладі");
var unlimited = new Basics.Step18.Membership { ValidTo = new(2027, 1, 31), VisitsLeft = null };
var desk = new Basics.Step18.BookingDesk();
Check(!desk.CanBook(unlimited, new(2027, 1, 18)), "безлімітному абонементу відмовлено: null > 0 є false");

Console.WriteLine("1.8 Відповідь із причиною");
var monday = new DateOnly(2027, 1, 18);
var gateway = new Basics.Step18.Answer.MembershipGateway(new(new()
{
    [1] = new(ValidTo: new(2027, 1, 31), VisitsLeft: null, FrozenUntil: null),
    [2] = new(ValidTo: new(2027, 1, 10), VisitsLeft: 5, FrozenUntil: null),
    [3] = new(ValidTo: new(2027, 1, 31), VisitsLeft: 0, FrozenUntil: null),
    [4] = new(ValidTo: new(2027, 1, 31), VisitsLeft: 5, FrozenUntil: new(2027, 1, 20)),
}));
foreach (var id in new[] { 1, 2, 3, 4, 5 })
{
    Console.WriteLine($"  клієнт {id}: {gateway.Check(id, monday)}");
}

Console.WriteLine("1.8 Повідомлення про факт");
var yoga = new Basics.Step18.Events.Session();
var olena = new Basics.Step18.Events.Membership(visitsLeft: 5);
yoga.Happened += olena.When;                    // Абонементи слухають, Розклад про це не знає
yoga.MarkAttendance(bookingId: 71, memberId: 1, monday);
yoga.MarkAttendance(bookingId: 71, memberId: 1, monday);   // натиснули двічі
Check(olena.VisitsLeft == 4, "дві однакові події, один списаний візит");

static void Check(bool condition, string what)
{
    if (!condition)
    {
        throw new InvalidOperationException($"Не підтвердилося: {what}");
    }

    Console.WriteLine($"  {what}");
}
