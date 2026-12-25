using GymBooking.Domain.Scheduling;

namespace GymBooking.Steps.Step24;

public class JournalWithGuids
{
    private readonly Dictionary<Guid, List<Guid>> _membersBySession = [];

    public void Open(Guid sessionId) => _membersBySession[sessionId] = [];

    public bool Book(Guid sessionId, Guid memberId)
    {
        if (!_membersBySession.TryGetValue(sessionId, out var members))
        {
            return false;   // «заняття не знайдено»
        }

        members.Add(memberId);
        return true;
    }
}

public class JournalWithTypedIds
{
    private readonly Dictionary<ClassSessionId, List<MemberId>> _membersBySession = [];

    public void Open(ClassSessionId sessionId) => _membersBySession[sessionId] = [];

    public bool Book(ClassSessionId sessionId, MemberId memberId)
    {
        if (!_membersBySession.TryGetValue(sessionId, out var members))
        {
            return false;
        }

        members.Add(memberId);
        return true;
    }
}

public class Step24Tests
{
    [Fact]
    public void Swapped_guids_compile_and_fail_silently()
    {
        var journal = new JournalWithGuids();
        Guid sessionId = Guid.NewGuid(), memberId = Guid.NewGuid();
        journal.Open(sessionId);

        journal.Book(memberId, sessionId).ShouldBeFalse();   // аргументи навпаки, компілятор мовчить
    }

    [Fact]
    public void Typed_ids_must_stand_in_their_places()
    {
        var journal = new JournalWithTypedIds();
        var sessionId = ClassSessionId.New();
        journal.Open(sessionId);

        journal.Book(sessionId, MemberId.New()).ShouldBeTrue();
        // journal.Book(MemberId.New(), sessionId);   // CS1503: не компілюється
    }

    [Fact]
    public void Default_id_is_still_possible() => default(TrainerId).Value.ShouldBe(Guid.Empty);
}
