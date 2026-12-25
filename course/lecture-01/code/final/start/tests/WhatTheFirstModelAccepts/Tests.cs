using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Start;

/// <summary>
/// Ці тести зелені, і саме в цьому біда: вони записують, які дурниці приймає модель лекції 1.
/// </summary>
public class WhatTheFirstModelAccepts
{
    private static readonly DateTime Noon = new(2027, 1, 18, 12, 0, 0);

    private static ClassSession Pilates(int capacity) =>
        new() { Id = 2, Title = "Пілатес", StartsAt = Noon, Capacity = capacity };

    [Fact]
    public void Session_with_minus_five_places()
    {
        var pilates = Pilates(-5);

        pilates.Book(new MemberId(1)).ShouldBe(BookingResult.Waitlisted);   // черга до місць, яких не буде
    }

    [Fact]
    public void Thirteenth_member_past_the_rule()
    {
        var pilates = Pilates(12);
        for (var id = 101; id <= 112; id++)
        {
            pilates.Book(new MemberId(id));
        }

        pilates.Booked.Add(new MemberId(1));   // «для своїх», повз метод Book

        pilates.Booked.Count.ShouldBe(13);
    }

    [Fact]
    public void Same_member_twice()
    {
        var pilates = Pilates(12);
        var olena = new MemberId(1);

        pilates.Book(olena);
        pilates.Book(olena);

        pilates.Booked.Count.ShouldBe(2);
    }

    [Fact]
    public void Smaller_hall_without_a_question()
    {
        var yoga = Pilates(20);
        for (var id = 101; id <= 115; id++)
        {
            yoga.Book(new MemberId(id));
        }

        yoga.Capacity = 12;   // перенесли в малу залу

        (yoga.Capacity - yoga.Booked.Count).ShouldBe(-3);
    }
}
