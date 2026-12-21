using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.CancelSession;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels;
using GymBooking.Presentation.ViewModels.Schedule;

namespace GymBooking.Presentation.Tests;

public sealed class SessionDetailsViewModelTests
{
    private static readonly Guid SessionId = Guid.NewGuid();
    private static readonly Guid OlenaId = Guid.NewGuid();

    private static SessionDetailsDto Details(SessionStatus status = SessionStatus.Scheduled, bool late = false) => new(
        new SessionSummaryDto(SessionId, "Йога", "Олена Коваль", "Зал 1",
            StudioClock.Monday9.AddHours(1), StudioClock.Monday9.AddHours(2), 10, 1, 1, status),
        CancellationReason: null,
        CancellationWouldBeLate: late,
        Bookings: [new AttendeeDto(OlenaId, "Олена Шевчук", AttendeeStatus.Booked)],
        Waitlist: [new WaitlistItemDto(1, Guid.NewGuid(), "Ігор Мельник")]);

    private static async Task<SessionDetailsViewModel> OpenAsync(Ui ui, SessionDetailsDto details)
    {
        ui.Sender.On<GetSessionDetails, SessionDetailsDto>(_ => details);
        var vm = new SessionDetailsViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);
        vm.ApplyParameters(new Dictionary<string, object> { [Routes.SessionIdParameter] = SessionId });
        await vm.AppearingCommand.ExecuteAsync(null);
        return vm;
    }

    [Fact]
    public async Task Planned_session_offers_booking_and_cancellation_but_not_attendance()
    {
        var vm = await OpenAsync(new Ui(), Details());

        vm.State.ShouldBe(PageState.Content);
        vm.CanBook.ShouldBeTrue();
        vm.CanCancelSession.ShouldBeTrue();
        var olena = vm.Bookings.ShouldHaveSingleItem();
        olena.CanCancel.ShouldBeTrue();
        olena.CanMarkVisit.ShouldBeFalse();
        olena.Initials.ShouldBe("ОШ");
        olena.StatusText.ShouldBe("Записано");
        vm.BookingsHeader.ShouldBe("Записані (1)");
        vm.WaitlistHeader.ShouldBe("Лист очікування (1)");
        vm.DayText.ShouldBe("понеділок, 1 лютого");
    }

    [Fact]
    public async Task Session_in_progress_offers_attendance_marks()
    {
        var vm = await OpenAsync(new Ui(), Details(SessionStatus.InProgress));

        vm.CanBook.ShouldBeFalse();
        vm.Bookings[0].CanCancel.ShouldBeFalse();
        vm.Bookings[0].CanMarkVisit.ShouldBeTrue();
        vm.Waitlist[0].CanLeave.ShouldBeFalse();
    }

    [Fact]
    public async Task Late_cancellation_warns_that_a_visit_will_be_consumed_and_refusal_sends_nothing()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui, Details(late: true));
        ui.Dialogs.ConfirmAnswer = false;

        await vm.CancelBookingCommand.ExecuteAsync(vm.Bookings[0]);

        ui.Dialogs.Confirmations.ShouldHaveSingleItem().Message.ShouldContain("спишеться візит");
        ui.Sender.SentOf<CancelBooking>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Successful_action_is_confirmed_with_a_toast_and_the_session_is_reloaded()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui, Details());
        ui.Sender.On<CancelBooking>(_ => Result.Success());

        await vm.CancelBookingCommand.ExecuteAsync(vm.Bookings[0]);

        ui.Sender.SentOf<CancelBooking>().ShouldHaveSingleItem().ShouldBe(new CancelBooking(SessionId, OlenaId));
        ui.Dialogs.Toasts.ShouldHaveSingleItem().ShouldBe("Запис клієнта Олена Шевчук скасовано");
        ui.Sender.SentOf<GetSessionDetails>().Count().ShouldBe(2);
    }

    [Fact]
    public async Task Business_rule_violation_is_shown_in_a_dialog()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui, Details(SessionStatus.InProgress));
        ui.Sender.On<MarkAttendance>(_ => new Error("BR-12", "Відмітку можна зробити від початку заняття до 24 годин після завершення."));

        await vm.MarkAttendanceCommand.ExecuteAsync(vm.Bookings[0]);

        ui.Dialogs.Alerts.ShouldHaveSingleItem().Message.ShouldStartWith("Відмітку можна зробити");
        ui.Dialogs.Toasts.ShouldBeEmpty();
        vm.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task Concurrency_conflict_is_explained_and_the_session_is_reloaded()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui, Details());
        ui.Sender.Throws<CancelBooking>(new ConcurrencyConflictException());

        await vm.CancelBookingCommand.ExecuteAsync(vm.Bookings[0]);

        var (title, message) = ui.Dialogs.Alerts.ShouldHaveSingleItem();
        title.ShouldBe("Дані щойно змінилися");
        message.ShouldBe(ConcurrencyConflictException.DefaultMessage);
        ui.Sender.SentOf<GetSessionDetails>().Count().ShouldBe(2);
        ui.Errors.Reported.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unexpected_exception_is_reported_and_the_person_sees_a_plain_message()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui, Details());
        ui.Sender.Throws<CancelBooking>(new InvalidOperationException("SQLite Error 13: database or disk is full"));

        await vm.CancelBookingCommand.ExecuteAsync(vm.Bookings[0]);

        ui.Errors.Reported.ShouldHaveSingleItem().Message.ShouldContain("disk is full");
        ui.Dialogs.Alerts.ShouldHaveSingleItem().Message.ShouldBe(ViewModelBase.UnexpectedErrorMessage);
    }

    [Fact]
    public async Task Cancelling_the_session_asks_for_a_reason_and_refusal_sends_nothing()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui, Details());
        ui.Dialogs.PromptAnswer = null;

        await vm.CancelSessionCommand.ExecuteAsync(null);
        ui.Sender.SentOf<CancelSession>().ShouldBeEmpty();

        ui.Dialogs.PromptAnswer = "Тренер захворів";
        ui.Sender.On<CancelSession>(_ => Result.Success());
        await vm.CancelSessionCommand.ExecuteAsync(null);

        ui.Sender.SentOf<CancelSession>().ShouldHaveSingleItem().Reason.ShouldBe("Тренер захворів");
    }

    [Fact]
    public async Task Missing_session_shows_the_error_state()
    {
        var ui = new Ui();
        ui.Sender.On<GetSessionDetails, SessionDetailsDto>(_ => new Error("Scheduling.SessionNotFound", "Заняття не знайдено."));
        var vm = new SessionDetailsViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Error);
        vm.ErrorMessage.ShouldBe("Заняття не знайдено.");
    }
}
