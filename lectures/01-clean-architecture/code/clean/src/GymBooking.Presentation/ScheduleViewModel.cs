using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application;

namespace GymBooking.Presentation;

public record SessionRow(long Id, string Title, string Details);

/// <summary>Стан екрана «Розклад» і дії на ньому. Про XAML і MAUI цей клас нічого не знає.</summary>
public class ScheduleViewModel : ObservableObject
{
    private readonly IScheduleSource _source;
    private readonly BookSession _bookSession;
    private string _member = "";
    private string _message = "";

    public ScheduleViewModel(IScheduleSource source, BookSession bookSession)
    {
        _source = source;
        _bookSession = bookSession;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        BookCommand = new AsyncRelayCommand<SessionRow>(BookAsync);
    }

    public ObservableCollection<SessionRow> Sessions { get; } = [];
    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand<SessionRow> BookCommand { get; }

    public string Member { get => _member; set => SetProperty(ref _member, value); }
    public string Message { get => _message; private set => SetProperty(ref _message, value); }

    private async Task LoadAsync()
    {
        Sessions.Clear();
        foreach (var s in await _source.GetDayAsync(DateOnly.FromDateTime(DateTime.Today)))
        {
            Sessions.Add(new SessionRow(s.Id, s.Title,
                $"{s.StartsAt:HH:mm}, вільно {s.Capacity - s.Members.Count} з {s.Capacity}"));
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
            _ => "Заняття вже немає в розкладі.",
        };
        await LoadAsync();
    }
}
