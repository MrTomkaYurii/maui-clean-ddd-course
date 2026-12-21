using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using Shouldly;
using Xunit;

namespace GymBooking.Domain.Tests;

public class ClassSessionTests
{
    private static readonly MemberId Olena = new(1), Ihor = new(2), Koval = new(3);

    [Fact]
    public void Member_gets_a_place_while_there_is_one()
    {
        var pilates = SessionWithPlaces(1);

        pilates.Book(Olena).ShouldBe(BookingResult.Booked);

        pilates.Booked.ShouldBe([Olena]);
    }

    [Fact]
    public void Thirteenth_member_goes_to_the_waitlist()
    {
        var pilates = SessionWithPlaces(12);
        for (var id = 101; id <= 112; id++)
        {
            pilates.Book(new MemberId(id));
        }

        pilates.Book(Ihor).ShouldBe(BookingResult.Waitlisted);

        pilates.Booked.Count.ShouldBe(12);
        pilates.Waitlist.ShouldBe([Ihor]);
    }

    [Fact]
    public void Released_place_goes_to_the_first_in_the_waitlist()
    {
        // Підготовка: єдине місце зайняла Олена, у черзі Ігор, за ним Коваль.
        var pilates = SessionWithPlaces(1);
        pilates.Book(Olena);
        pilates.Book(Ihor);
        pilates.Book(Koval);

        // Дія: рівно один виклик, який перевіряємо.
        pilates.Cancel(Olena);

        // Перевірка: місце вже в Ігоря, Коваль став першим у черзі.
        pilates.Booked.ShouldBe([Ihor]);
        pilates.Waitlist.ShouldBe([Koval]);
    }

    [Fact]
    public void Released_place_stays_free_when_nobody_waits()
    {
        var pilates = SessionWithPlaces(2);
        pilates.Book(Olena);
        pilates.Book(Ihor);

        pilates.Cancel(Olena);

        pilates.Booked.ShouldBe([Ihor]);
    }

    [Fact]
    public void Leaving_the_waitlist_does_not_promote_anyone()
    {
        var pilates = SessionWithPlaces(1);
        pilates.Book(Olena);
        pilates.Book(Ihor);
        pilates.Book(Koval);

        pilates.Cancel(Ihor);

        pilates.Booked.ShouldBe([Olena]);
        pilates.Waitlist.ShouldBe([Koval]);
    }

    private static ClassSession SessionWithPlaces(int capacity) => new()
    {
        Id = 2,
        Title = "Пілатес",
        StartsAt = new DateTime(2027, 1, 18, 12, 0, 0),
        Capacity = capacity,
    };
}
