using GymBooking.Domain;
using Shouldly;
using Xunit;

namespace GymBooking.Domain.Tests;

public class BookingRulesTests
{
    [Fact]
    public void Full_session_has_no_free_place()
    {
        var session = new ClassSession { Capacity = 12 };
        for (var i = 1; i <= 12; i++)
        {
            session.Members.Add($"Клієнт {i}");
        }

        BookingRules.HasFreePlace(session).ShouldBeFalse();
    }

    [Theory]
    [InlineData(10, 0, true)]   // рівно дві години: ще можна
    [InlineData(10, 1, false)]  // хвилиною пізніше: уже ні
    public void Cancellation_closes_two_hours_before_start(int hour, int minute, bool expected)
    {
        var day = new DateTime(2027, 1, 18);
        var session = new ClassSession { StartsAt = day.AddHours(12) };

        BookingRules.CanCancel(session, day.AddHours(hour).AddMinutes(minute)).ShouldBe(expected);
    }
}
