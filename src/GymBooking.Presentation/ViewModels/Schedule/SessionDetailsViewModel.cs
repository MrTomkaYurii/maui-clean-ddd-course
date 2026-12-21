using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.CancelSession;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.LeaveWaitlist;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Application.Scheduling.RecordNoShow;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Schedule;

/// <summary>
/// Картка заняття: хто записаний, хто в черзі, і всі дії адміністратора із UC-02…UC-05.
/// Кожна дія, що списує візит або не скасовується, спершу просить підтвердження,
/// а після успіху екран перечитує заняття: лічильники і черга змінюються разом.
/// </summary>
public sealed partial class SessionDetailsViewModel(
    ISender sender,
    INavigator navigator,
    TimeProvider time,
    IDialogService dialogs,
    IErrorReporter errors) : ViewModelBase(dialogs, errors), INavigationTarget, IPageLifecycle
{
    public const int MaxReasonLength = 200;

    private Guid _sessionId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBook), nameof(CanCancelSession))]
    public partial SessionCardViewModel? Summary { get; set; }

    [ObservableProperty]
    public partial string? CancellationReason { get; set; }

    /// <summary>Скасування запису зараз буде пізнім і спише візит (BR-04, UC-04 3а).</summary>
    [ObservableProperty]
    public partial bool CancellationWouldBeLate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BookingsHeader))]
    public partial IReadOnlyList<AttendeeItemViewModel> Bookings { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaitlist), nameof(WaitlistHeader))]
    public partial IReadOnlyList<WaitlistItemViewModel> Waitlist { get; set; } = [];

    [ObservableProperty]
    public partial string DayText { get; set; } = string.Empty;

    public bool CanBook => _status == SessionStatus.Scheduled;

    public bool CanCancelSession => _status == SessionStatus.Scheduled;

    public bool HasWaitlist => Waitlist.Count > 0;

    public string BookingsHeader => $"Записані ({Bookings.Count(b => b.Status == AttendeeStatus.Booked)})";

    public string WaitlistHeader => $"Лист очікування ({Waitlist.Count})";

    private SessionStatus _status = SessionStatus.Completed;

    public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.TryGetValue(Routes.SessionIdParameter, out var value) && value is Guid id)
        {
            _sessionId = id;
        }
    }

    [RelayCommand]
    private Task AppearingAsync() => LoadAsync(showSpinner: Summary is null);

    [RelayCommand]
    private Task RetryAsync() => LoadAsync(showSpinner: true);

    [RelayCommand]
    private Task BookMemberAsync() => navigator.GoToAsync(Routes.MemberPicker, new Dictionary<string, object>
    {
        [Routes.SessionIdParameter] = _sessionId,
    });

    [RelayCommand]
    private async Task CancelBookingAsync(AttendeeItemViewModel attendee)
    {
        ArgumentNullException.ThrowIfNull(attendee);
        var message = CancellationWouldBeLate
            ? $"До початку менше двох годин, тож скасування буде пізнім: з абонемента клієнта {attendee.Name} спишеться візит."
            : "Місце звільниться, і його автоматично отримає перший у листі очікування.";
        if (!await Dialogs.ConfirmAsync("Скасувати запис?", message, "Скасувати запис", "Залишити"))
        {
            return;
        }

        await RunAndReloadAsync(
            () => sender.SendAsync(new CancelBooking(_sessionId, attendee.MemberId)),
            $"Запис клієнта {attendee.Name} скасовано");
    }

    [RelayCommand]
    private Task MarkAttendanceAsync(AttendeeItemViewModel attendee)
    {
        ArgumentNullException.ThrowIfNull(attendee);
        return RunAndReloadAsync(
            () => sender.SendAsync(new MarkAttendance(_sessionId, attendee.MemberId)),
            $"{attendee.Name}: відвідування відмічено");
    }

    [RelayCommand]
    private async Task RecordNoShowAsync(AttendeeItemViewModel attendee)
    {
        ArgumentNullException.ThrowIfNull(attendee);
        if (!await Dialogs.ConfirmAsync(
                "Відмітити неявку?",
                $"З абонемента клієнта {attendee.Name} спишеться візит (BR-08).",
                "Відмітити неявку"))
        {
            return;
        }

        await RunAndReloadAsync(
            () => sender.SendAsync(new RecordNoShow(_sessionId, attendee.MemberId)),
            $"{attendee.Name}: неявку відмічено");
    }

    [RelayCommand]
    private async Task LeaveWaitlistAsync(WaitlistItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!await Dialogs.ConfirmAsync("Прибрати з черги?", $"{item.Name} більше не чекатиме на місце.", "Прибрати"))
        {
            return;
        }

        await RunAndReloadAsync(
            () => sender.SendAsync(new LeaveWaitlist(_sessionId, item.MemberId)),
            $"{item.Name}: прибрано з листа очікування");
    }

    [RelayCommand]
    private async Task CancelSessionAsync()
    {
        var reason = await Dialogs.PromptAsync(
            "Скасувати заняття?",
            "Усі записи буде скасовано без списання візитів (BR-11). Вкажіть причину для клієнтів.",
            "Скасувати заняття",
            "Наприклад: тренер захворів",
            MaxReasonLength);
        if (reason is null)
        {
            return;
        }

        await RunAndReloadAsync(() => sender.SendAsync(new CancelSession(_sessionId, reason)), "Заняття скасовано");
    }

    protected override Task ReloadAfterConflictAsync() => LoadAsync(showSpinner: false);

    private async Task RunAndReloadAsync(Func<Task<Result>> action, string successMessage)
    {
        if (await ExecuteAsync(action))
        {
            await Dialogs.ToastAsync(successMessage);
            await LoadAsync(showSpinner: false);
        }
    }

    private Task LoadAsync(bool showSpinner) => LoadPageAsync(async () =>
    {
        var result = await sender.QueryAsync<GetSessionDetails, SessionDetailsDto>(new GetSessionDetails(_sessionId));
        if (result.IsFailure)
        {
            return result;
        }

        var details = result.Value;
        _status = details.Summary.Status;
        Summary = new SessionCardViewModel(details.Summary, time);
        Title = details.Summary.Title;
        DayText = StudioFormat.LongDay(DateOnly.FromDateTime(time.ToStudio(details.Summary.Start).DateTime));
        CancellationReason = details.CancellationReason;
        CancellationWouldBeLate = details.CancellationWouldBeLate && details.Summary.Status == SessionStatus.Scheduled;
        Bookings = details.Bookings.Select(b => new AttendeeItemViewModel(b, details.Summary.Status)).ToList();
        Waitlist = details.Waitlist
            .Select(w => new WaitlistItemViewModel(w, details.Summary.Status == SessionStatus.Scheduled))
            .ToList();
        State = PageState.Content;
        return result;
    }, showSpinner);
}
