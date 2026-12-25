using GymBooking.Application;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Presentation.Tests;

public class ScheduleViewModelTests
{
    private static readonly MemberListItem Ihor = new(MemberId.New(), "Ігор");
    private static readonly DateTimeOffset Nine = new(2027, 1, 18, 9, 0, 0, TimeSpan.Zero);

    private readonly ClassSession _pilates = CreatePilates();
    private readonly ScheduleViewModel _viewModel;

    public ScheduleViewModelTests()
    {
        var studio = new StudioStub(_pilates, Ihor);
        var clock = new StoppedClock(Nine);
        _viewModel = new ScheduleViewModel(studio, studio,
            new BookSession(studio, clock), new CancelBooking(studio, clock), clock);
    }

    [Fact]
    public async Task Row_shows_time_and_free_places()
    {
        await _viewModel.LoadCommand.ExecuteAsync(null);

        _viewModel.Sessions.Single().Details.ShouldBe("12:00, вільно 1 з 1");
    }

    [Fact]
    public async Task Screen_tells_the_number_in_the_queue()
    {
        _pilates.Book(MemberId.New(), Nine);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Member = Ihor;

        await _viewModel.BookCommand.ExecuteAsync(_viewModel.Sessions.Single());

        _viewModel.Message.ShouldBe("Ігор: місць немає, номер у черзі 1.");
        _viewModel.Sessions.Single().Details.ShouldBe("12:00, вільно 0 з 1, у черзі 1");
    }

    [Fact]
    public async Task Broken_rule_is_shown_in_the_words_of_the_model()
    {
        _pilates.Book(Ihor.Id, Nine);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Member = Ihor;

        await _viewModel.BookCommand.ExecuteAsync(_viewModel.Sessions.Single());

        _viewModel.Message.ShouldBe(SchedulingErrors.AlreadyBooked.Message);
    }

    private static ClassSession CreatePilates()
    {
        var one = Capacity.Create(1).Value;
        return ClassSession.Schedule(
            SessionTitle.Create("Пілатес").Value,
            Trainer.Add(TrainerName.Create("Ірина Мельник").Value),
            Hall.Add(HallName.Create("Мала зала").Value, one),
            TimeSlot.Create(Nine.AddHours(3), TimeSpan.FromHours(1)).Value,
            one, Nine.AddDays(-1)).Value;
    }

    /// <summary>Обидва порти екрана в одному класі: одне заняття, один клієнт.</summary>
    private sealed class StudioStub(ClassSession session, MemberListItem member) : IScheduleSource, IMemberDirectory
    {
        public Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day) =>
            Task.FromResult<IReadOnlyList<ClassSession>>([session]);

        public Task<ClassSession?> FindAsync(ClassSessionId id) => Task.FromResult<ClassSession?>(session);

        public Task SaveAsync(ClassSession changed) => Task.CompletedTask;

        public Task<IReadOnlyList<MemberListItem>> GetAllAsync() =>
            Task.FromResult<IReadOnlyList<MemberListItem>>([member]);
    }

    private sealed class StoppedClock(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override DateTimeOffset GetUtcNow() => now;
    }
}
