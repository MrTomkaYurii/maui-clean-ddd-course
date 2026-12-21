using GymBooking.Application;
using GymBooking.Domain;
using Shouldly;
using Xunit;

namespace GymBooking.Presentation.Tests;

public class ScheduleViewModelTests
{
    private readonly ClassSession _pilates = new()
    {
        Id = 2, Title = "Пілатес", StartsAt = new DateTime(2027, 1, 18, 12, 0, 0), Capacity = 1,
    };

    private ScheduleViewModel CreateViewModel()
    {
        var source = new OneSessionSource(_pilates);
        return new ScheduleViewModel(source, new BookSession(source),
            new CancelBooking(source, TimeProvider.System), TimeProvider.System);
    }

    [Fact]
    public async Task Row_shows_time_and_free_places()
    {
        var viewModel = CreateViewModel();

        await viewModel.LoadCommand.ExecuteAsync(null);

        viewModel.Sessions.Single().Details.ShouldBe("12:00, вільно 1 з 1");
    }

    [Fact]
    public async Task Screen_explains_why_there_is_no_booking()
    {
        _pilates.Members.Add("Олена");
        var viewModel = CreateViewModel();
        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.Member = "Ігор";

        await viewModel.BookCommand.ExecuteAsync(viewModel.Sessions.Single());

        viewModel.Message.ShouldBe("На «Пілатес» немає вільних місць.");
    }

    private class OneSessionSource(ClassSession session) : IScheduleSource
    {
        public Task<IReadOnlyList<ClassSession>> GetDayAsync(DateOnly day) =>
            Task.FromResult<IReadOnlyList<ClassSession>>([session]);

        public Task<ClassSession?> FindAsync(long sessionId) => Task.FromResult<ClassSession?>(session);

        public Task SaveAsync(ClassSession changed) => Task.CompletedTask;
    }
}
