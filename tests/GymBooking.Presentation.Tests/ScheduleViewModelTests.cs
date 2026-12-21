using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels;
using GymBooking.Presentation.ViewModels.Schedule;

namespace GymBooking.Presentation.Tests;

public sealed class ScheduleViewModelTests
{
    private static SessionSummaryDto Session(
        string title, DateTimeOffset start, int capacity = 10, int occupied = 3, int waitlisted = 0,
        SessionStatus status = SessionStatus.Scheduled) =>
        new(Guid.NewGuid(), title, "Олена Коваль", "Зал 1", start, start.AddHours(1), capacity, occupied, waitlisted, status);

    private static ScheduleViewModel Create(Ui ui) => new(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);

    [Fact]
    public void Day_strip_covers_two_weeks_starting_today_in_studio_time()
    {
        var vm = Create(new Ui());

        vm.Days.Count.ShouldBe(ScheduleViewModel.DaysAhead);
        vm.Days[0].Date.ShouldBe(new DateOnly(2027, 2, 1));
        vm.Days[0].IsToday.ShouldBeTrue();
        vm.Days[0].IsSelected.ShouldBeTrue();
        vm.Days[0].DayName.ShouldBe("пн");
        vm.DayHeading.ShouldBe("Понеділок, 1 лютого");
    }

    [Fact]
    public async Task Screen_reader_hears_which_day_is_selected()
    {
        var vm = Create(new Ui());

        vm.Days[0].AccessibleName.ShouldBe("понеділок, 1 лютого, сьогодні, обрано");
        await vm.SelectDayCommand.ExecuteAsync(vm.Days[1]);

        vm.Days[0].AccessibleName.ShouldBe("понеділок, 1 лютого, сьогодні");
        vm.Days[1].AccessibleName.ShouldBe("вівторок, 2 лютого, обрано");
    }

    [Fact]
    public async Task Cards_show_studio_time_and_free_places()
    {
        var ui = new Ui();
        // База повертає моменти в UTC: 16:00Z — це 18:00 за зимовим часом студії.
        ui.Sender.On<GetSchedule, IReadOnlyList<SessionSummaryDto>>(_ =>
            Result.Success<IReadOnlyList<SessionSummaryDto>>([Session("Йога", new DateTimeOffset(2027, 2, 1, 16, 0, 0, TimeSpan.Zero))]));
        var vm = Create(ui);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Content);
        var card = vm.Sessions.ShouldHaveSingleItem();
        card.TimeRange.ShouldBe("18:00–19:00");
        card.EndTime.ShouldBe("до 19:00");
        card.Badge.ShouldBe(SessionBadge.Open);
        card.BadgeText.ShouldBe("Вільно: 7 місць");
        card.FillRatio.ShouldBe(0.3, tolerance: 0.001);
        card.AccessibleDescription.ShouldStartWith("Йога, 18:00–19:00, Олена Коваль, Зал 1.");
    }

    [Fact]
    public async Task Full_session_with_queue_is_marked_as_full()
    {
        var ui = new Ui();
        ui.Sender.On<GetSchedule, IReadOnlyList<SessionSummaryDto>>(_ => Result.Success<IReadOnlyList<SessionSummaryDto>>(
            [Session("Пілатес", StudioClock.Monday9.AddHours(3), capacity: 4, occupied: 4, waitlisted: 2)]));
        var vm = Create(ui);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.Sessions[0].Badge.ShouldBe(SessionBadge.Full);
        vm.Sessions[0].BadgeText.ShouldBe("Повне · у черзі 2");
    }

    [Fact]
    public async Task Day_without_sessions_shows_the_empty_state()
    {
        var ui = new Ui();
        ui.Sender.On<GetSchedule, IReadOnlyList<SessionSummaryDto>>(_ => Result.Success<IReadOnlyList<SessionSummaryDto>>([]));
        var vm = Create(ui);

        await vm.ToggleOnlyOpenCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Empty);
        vm.EmptyMessage.ShouldContain("можна записатися");
        ui.Sender.SentOf<GetSchedule>().ShouldHaveSingleItem().OnlyOpenForBooking.ShouldBeTrue();
    }

    [Fact]
    public async Task Failed_query_shows_the_error_state_with_the_reason()
    {
        var ui = new Ui();
        ui.Sender.On<GetSchedule, IReadOnlyList<SessionSummaryDto>>(_ => new Error("Validation", "Період не довший за 31 день."));
        var vm = Create(ui);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Error);
        vm.ErrorMessage.ShouldBe("Період не довший за 31 день.");
    }

    [Fact]
    public async Task Late_answer_for_a_previous_day_does_not_overwrite_the_selected_day()
    {
        var ui = new Ui();
        var answers = new Dictionary<DateOnly, TaskCompletionSource<object>>();
        ui.Sender.OnAsync<GetSchedule>(q =>
        {
            answers[q.From] = new TaskCompletionSource<object>();
            return answers[q.From].Task;
        });
        var vm = Create(ui);

        var tuesday = vm.SelectDayCommand.ExecuteAsync(vm.Days[1]);
        var wednesday = vm.SelectDayCommand.ExecuteAsync(vm.Days[2]);

        // Середа відповідає першою, вівторок запізнюється.
        answers[vm.Days[2].Date].SetResult(Result.Success<IReadOnlyList<SessionSummaryDto>>(
            [Session("Середа", new DateTimeOffset(2027, 2, 3, 16, 0, 0, TimeSpan.Zero))]));
        answers[vm.Days[1].Date].SetResult(Result.Success<IReadOnlyList<SessionSummaryDto>>(
            [Session("Вівторок", new DateTimeOffset(2027, 2, 2, 16, 0, 0, TimeSpan.Zero))]));
        await Task.WhenAll(tuesday, wednesday);

        vm.SelectedDay.ShouldBe(vm.Days[2]);
        vm.Sessions.ShouldHaveSingleItem().Title.ShouldBe("Середа");
        vm.Days.Count(d => d.IsSelected).ShouldBe(1);
    }

    [Fact]
    public async Task Tapping_a_card_opens_the_session_with_its_id()
    {
        var ui = new Ui();
        var dto = Session("Йога", StudioClock.Monday9.AddHours(2));
        ui.Sender.On<GetSchedule, IReadOnlyList<SessionSummaryDto>>(_ => Result.Success<IReadOnlyList<SessionSummaryDto>>([dto]));
        var vm = Create(ui);
        await vm.AppearingCommand.ExecuteAsync(null);

        await vm.OpenSessionCommand.ExecuteAsync(vm.Sessions[0]);

        var (route, parameters) = ui.Navigator.Visited.ShouldHaveSingleItem();
        route.ShouldBe(Routes.SessionDetails);
        parameters![Routes.SessionIdParameter].ShouldBe(dto.Id);
    }
}
