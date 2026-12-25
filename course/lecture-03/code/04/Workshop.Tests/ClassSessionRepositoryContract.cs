using GymBooking.Application.Tests.Fakes;
using GymBooking.Workshop.Step42_Ports;
using GymBooking.Workshop.Step48_Doubles;

namespace GymBooking.Workshop.Tests;

/// <summary>Контракт порту: ці вимоги виконує кожна реалізація, хоч у пам'яті, хоч у базі.</summary>
public abstract class ClassSessionRepositoryContract
{
    private static readonly DateTimeOffset Noon = TestApp.Monday9.AddHours(3);

    protected abstract IClassSessionRepository Create();

    [Fact]
    public async Task Added_session_is_found_by_id()
    {
        var repository = Create();
        var session = At(Noon);
        repository.Add(session);

        (await repository.GetByIdAsync(session.Id)).ShouldBe(session);
    }

    [Fact]
    public async Task Unknown_id_gives_null() =>
        (await Create().GetByIdAsync(ClassSessionId.New())).ShouldBeNull();

    [Fact]
    public async Task Lower_bound_is_included_and_upper_bound_is_not()
    {
        var repository = Create();
        var (first, last) = (At(Noon), At(Noon.AddHours(2)));
        repository.Add(first);
        repository.Add(last);

        (await repository.ListStartingBetweenAsync(Noon, Noon.AddHours(2))).ShouldBe([first]);
    }

    private static ClassSession At(DateTimeOffset start)
    {
        using var app = new TestApp();
        return app.AddSession(app.AddTrainer(), app.AddHall(), start);
    }
}

public sealed class DictionarySessionsContract : ClassSessionRepositoryContract
{
    protected override IClassSessionRepository Create() => new DictionarySessions();
}

public sealed class InMemorySessionsContract : ClassSessionRepositoryContract
{
    protected override IClassSessionRepository Create() => new InMemoryClassSessionRepository(new InMemoryStore());
}

public sealed class KindSessionsContract
{
    [Fact]
    public async Task Kind_double_breaks_the_contract()
    {
        var contract = new Probe();
        await contract.Added_session_is_found_by_id();
        await contract.Unknown_id_gives_null();

        // Третя вимога ловить дублера, який повертає зайве заняття.
        await Assert.ThrowsAsync<ShouldAssertException>(contract.Lower_bound_is_included_and_upper_bound_is_not);
    }

    private sealed class Probe : ClassSessionRepositoryContract
    {
        protected override IClassSessionRepository Create() => new KindSessions();
    }
}
