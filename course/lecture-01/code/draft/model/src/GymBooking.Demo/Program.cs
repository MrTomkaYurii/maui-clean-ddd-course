using GymBooking.Domain.Integration;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Абонементи: хто ці люди і що вони купили.
Member[] members =
[
    new() { Id = new(1), Name = "Олена" },
    new() { Id = new(2), Name = "Ігор" },
    new() { Id = new(3), Name = "Коваль" },
];
Membership[] memberships =
[
    new() { MemberId = new(1), ValidTo = new(2027, 1, 31), VisitsLeft = 5 },
    new() { MemberId = new(2), ValidTo = new(2027, 2, 10) },
    new() { MemberId = new(3), ValidTo = new(2027, 1, 10), VisitsLeft = 2 },
];

// Розклад: заняття, у якому лишилося одне місце з дванадцяти.
var pilates = new ClassSession
{
    Id = 2,
    Title = "Пілатес",
    StartsAt = new DateTime(2027, 1, 18, 12, 0, 0),
    Capacity = 12,
};
for (var id = 101; id <= 111; id++)
{
    pilates.Book(new MemberId(id));
}

var reception = new Reception(new MembershipGateway(memberships));

Console.WriteLine($"{pilates.Title}, {pilates.StartsAt:dd.MM HH:mm}, вільних місць: 1");
foreach (var member in members)
{
    Console.WriteLine($"  {member.Name}: {reception.Book(pilates, member.Id)}");
}

pilates.Cancel(new MemberId(1));
var promoted = members.Single(m => m.Id == pilates.Booked[^1]);
Console.WriteLine($"Олена скасувала запис. Місце отримує: {promoted.Name}");
Console.WriteLine($"Записано {pilates.Booked.Count}, у черзі {pilates.Waitlist.Count}");
