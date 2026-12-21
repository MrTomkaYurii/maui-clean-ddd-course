namespace GymBooking.Steps.Step26;

/// <summary>Записи й лічильник живуть окремо: оновлює їх той, хто пам'ятає про обидва.</summary>
public class LooseJournal
{
    public int FreePlaces { get; set; } = 1;

    public List<string> Booked { get; } = [];
}

/// <summary>Список захищено лише назвою інтерфейсу.</summary>
public class LeakySession
{
    private readonly List<string> _booked = ["Коваль"];

    public IReadOnlyList<string> Booked => _booked;
}

public class SealedSession
{
    private readonly List<string> _booked = ["Коваль"];

    public IReadOnlyList<string> Booked => _booked.AsReadOnly();
}

public class Step26Tests
{
    [Fact]
    public void Two_steps_let_another_action_in_between()
    {
        var journal = new LooseJournal();

        // Два адміністратори встигли запитати, перш ніж хтось із них записав.
        var firstSees = journal.FreePlaces;
        var secondSees = journal.FreePlaces;
        if (firstSees > 0)
        {
            journal.Booked.Add("Олена");
            journal.FreePlaces--;
        }

        if (secondSees > 0)
        {
            journal.Booked.Add("Ігор");
            journal.FreePlaces--;
        }

        journal.Booked.Count.ShouldBe(2);
        journal.FreePlaces.ShouldBe(-1);
    }

    [Fact]
    public void Interface_alone_does_not_protect_the_list()
    {
        var session = new LeakySession();

        ((List<string>)session.Booked).Clear();

        session.Booked.ShouldBeEmpty();
    }

    [Fact]
    public void Wrapper_protects_the_list() =>
        Should.Throw<InvalidCastException>(() => ((List<string>)new SealedSession().Booked).Clear());
}
