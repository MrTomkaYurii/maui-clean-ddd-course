namespace GymBooking.Lab;

/// <summary>Обіцянки порту. Кожен адаптер успадковує цей набір перевірок і мусить пройти його весь.</summary>
public abstract class ScheduleSourceContract
{
    protected abstract IScheduleSource CreateSource();

    [Fact]
    public void Unknown_session_is_null_and_not_an_exception() =>
        CreateSource().Find(sessionId: 404).ShouldBeNull();

    [Fact]
    public void Day_is_never_null() =>
        CreateSource().GetDay(new DateOnly(2027, 1, 18)).ShouldNotBeNull();
}

public class InMemoryScheduleSourceTests : ScheduleSourceContract
{
    protected override IScheduleSource CreateSource() => new InMemoryScheduleSource();
}

public class EmptyScheduleSourceTests : ScheduleSourceContract
{
    protected override IScheduleSource CreateSource() => new EmptyScheduleSource();
}
