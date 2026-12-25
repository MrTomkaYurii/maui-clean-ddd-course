namespace GymBooking.Lab;

/// <summary>Та сама послідовність, що й у методі натискання: порахувати, зачекати на базу, додати.</summary>
public class NaiveBooking(int capacity)
{
    public List<string> Booked { get; } = [];

    public async Task BookAsync(string member, Task databaseResponse)
    {
        if (Booked.Count >= capacity)
        {
            return;
        }

        await databaseResponse;
        Booked.Add(member);
    }
}

public class RaceTests
{
    [Fact]
    public async Task Two_members_take_the_only_place()
    {
        var session = new NaiveBooking(capacity: 1);
        var database = new TaskCompletionSource();

        // Обидва рази перевірка вже пройшла, а відповіді бази ще немає.
        var olena = session.BookAsync("Олена", database.Task);
        var ihor = session.BookAsync("Ігор", database.Task);
        database.SetResult();
        await Task.WhenAll(olena, ihor);

        session.Booked.Count.ShouldBe(2);   // місце одне, а записаних двоє
    }
}
