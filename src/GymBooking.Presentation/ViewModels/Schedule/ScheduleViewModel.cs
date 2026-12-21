using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Common;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Schedule;

/// <summary>
/// Розклад на обраний день (UC-01). Стрічка з двох тижнів, перемикач «лише відкриті для запису»,
/// оновлення жестом і чотири стани сторінки. Дані перечитуються щоразу, коли екран з'являється:
/// після запису клієнта на іншому екрані лічильники в картках мають бути актуальними.
/// </summary>
public sealed partial class ScheduleViewModel : ViewModelBase, IPageLifecycle
{
    public const int DaysAhead = 14;

    private readonly ISender _sender;
    private readonly INavigator _navigator;
    private readonly TimeProvider _time;
    private int _loadVersion;

    public ScheduleViewModel(
        ISender sender, INavigator navigator, TimeProvider time, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        _time = time;
        Title = "Розклад";

        var today = time.Today();
        Days = new ObservableCollection<DayChipViewModel>(
            Enumerable.Range(0, DaysAhead).Select(i => new DayChipViewModel(today.AddDays(i), i == 0)));
        SelectedDay = Days[0];
        SelectedDay.IsSelected = true;
    }

    public ObservableCollection<DayChipViewModel> Days { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DayHeading))]
    public partial DayChipViewModel SelectedDay { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmptyMessage))]
    public partial bool OnlyOpenForBooking { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<SessionCardViewModel> Sessions { get; set; } = [];

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    /// <summary>«Понеділок, 1 лютого» з великої літери.</summary>
    public string DayHeading
    {
        get
        {
            var text = StudioFormat.LongDay(SelectedDay.Date);
            return char.ToUpper(text[0], StudioFormat.Culture) + text[1..];
        }
    }

    public string EmptyMessage => OnlyOpenForBooking
        ? "На цей день немає занять, на які ще можна записатися."
        : "На цей день занять не заплановано.";

    [RelayCommand]
    private Task AppearingAsync() => LoadAsync(showSpinner: Sessions.Count == 0);

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            await LoadAsync(showSpinner: false);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    /// <remarks>
    /// Паралельні виконання дозволено свідомо: інакше, поки вантажиться один день, кнопки інших
    /// днів були б вимкнені. Від змішування відповідей захищає номер версії в <see cref="LoadAsync"/>.
    /// </remarks>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SelectDayAsync(DayChipViewModel day)
    {
        ArgumentNullException.ThrowIfNull(day);
        if (day == SelectedDay)
        {
            return Task.CompletedTask;
        }

        SelectedDay.IsSelected = false;
        day.IsSelected = true;
        SelectedDay = day;
        return LoadAsync(showSpinner: true);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ToggleOnlyOpenAsync()
    {
        OnlyOpenForBooking = !OnlyOpenForBooking;
        return LoadAsync(showSpinner: true);
    }

    [RelayCommand]
    private Task OpenSessionAsync(SessionCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return _navigator.GoToAsync(Routes.SessionDetails, new Dictionary<string, object>
        {
            [Routes.SessionIdParameter] = card.Id,
        });
    }

    [RelayCommand]
    private Task NewSessionAsync() => _navigator.GoToAsync(Routes.NewSession);

    /// <summary>
    /// Відповіді можуть прийти не в тому порядку, у якому їх просили: людина швидко гортає дні,
    /// а запит за понеділок завершується пізніше за запит за середу. Номер версії відкидає
    /// застарілі відповіді, інакше під заголовком «Середа» опинилися б заняття понеділка.
    /// </summary>
    private Task LoadAsync(bool showSpinner)
    {
        var version = ++_loadVersion;
        var day = SelectedDay.Date;
        var onlyOpen = OnlyOpenForBooking;
        return LoadPageAsync(async () =>
        {
            var result = await _sender.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
                new GetSchedule(day, day, onlyOpen));
            if (version != _loadVersion)
            {
                return Result.Success();
            }

            if (result.IsSuccess)
            {
                Sessions = result.Value.Select(s => new SessionCardViewModel(s, _time)).ToList();
                State = Sessions.Count == 0 ? PageState.Empty : PageState.Content;
            }

            return result;
        }, showSpinner);
    }
}
