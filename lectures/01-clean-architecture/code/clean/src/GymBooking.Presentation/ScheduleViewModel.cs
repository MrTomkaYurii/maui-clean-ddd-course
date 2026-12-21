using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application;

namespace GymBooking.Presentation;

/// <summary>Стан екрана «Розклад» і дії на ньому. Про XAML і MAUI цей клас нічого не знає.</summary>
public class ScheduleViewModel : ObservableObject
{
    private readonly IScheduleSource _source;
    private readonly BookSession _bookSession;
    private readonly CancelBooking _cancelBooking;
    private readonly TimeProvider _time;
    private string _member = "";
    private string _message = "";

    public ScheduleViewModel(
        IScheduleSource source, BookSession bookSession, CancelBooking cancelBooking, TimeProvider time)
    {
        _source = source;
        _bookSession = bookSession;
        _cancelBooking = cancelBooking;
        _time = time;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        BookCommand = new AsyncRelayCommand<SessionRow>(BookAsync);
        CancelCommand = new AsyncRelayCommand<SessionRow>(CancelAsync);
    }

    public ObservableCollection<SessionRow> Sessions { get; } = [];
    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand<SessionRow> BookCommand { get; }
    public IAsyncRelayCommand<SessionRow> CancelCommand { get; }

    /// <summary>Прізвище, яке вводить адміністратор.</summary>
    public string Member
    {
        get => _member;
        set => SetProperty(ref _member, value);
    }

    /// <summary>Відповідь на останню дію.</summary>
    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    private async Task LoadAsync()
    {
        var today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        var sessions = await _source.GetDayAsync(today);

        Sessions.Clear();
        foreach (var session in sessions)
        {
            var free = session.Capacity - session.Members.Count;
            Sessions.Add(new SessionRow(session.Id, session.Title,
                $"{session.StartsAt:HH:mm}, вільно {free} з {session.Capacity}"));
        }
    }

    private async Task BookAsync(SessionRow? row)
    {
        if (row is null || string.IsNullOrWhiteSpace(Member))
        {
            Message = "Введіть прізвище клієнта.";
            return;
        }

        Message = await _bookSession.ExecuteAsync(row.Id, Member) switch
        {
            BookingOutcome.Booked => $"{Member}: запис на «{row.Title}» є.",
            BookingOutcome.NoPlaces => $"На «{row.Title}» немає вільних місць.",
            _ => "Цього заняття вже немає в розкладі.",
        };
        await LoadAsync();
    }

    private async Task CancelAsync(SessionRow? row)
    {
        if (row is null || string.IsNullOrWhiteSpace(Member))
        {
            Message = "Введіть прізвище клієнта.";
            return;
        }

        Message = await _cancelBooking.ExecuteAsync(row.Id, Member) switch
        {
            CancellationOutcome.Cancelled => $"{Member}: запис на «{row.Title}» скасовано.",
            CancellationOutcome.TooLate => "Скасувати можна не пізніше ніж за дві години до початку.",
            _ => $"{Member}: запису на «{row.Title}» не знайдено.",
        };
        await LoadAsync();
    }
}
