using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Presentation;

/// <summary>Стан екрана «Розклад» і дії на ньому. Про XAML і MAUI цей клас нічого не знає.</summary>
public sealed class ScheduleViewModel : ObservableObject
{
    private const string ChooseMember = "Спершу виберіть клієнта.";

    private readonly IScheduleSource _source;
    private readonly IMemberDirectory _directory;
    private readonly BookSession _bookSession;
    private readonly CancelBooking _cancelBooking;
    private readonly TimeProvider _time;
    private IReadOnlyList<MemberListItem> _members = [];
    private MemberListItem? _member;
    private string _message = "";

    public ScheduleViewModel(
        IScheduleSource source, IMemberDirectory directory,
        BookSession bookSession, CancelBooking cancelBooking, TimeProvider time)
    {
        _source = source;
        _directory = directory;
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

    /// <summary>Клієнти, з яких вибирає адміністратор.</summary>
    public IReadOnlyList<MemberListItem> Members
    {
        get => _members;
        private set => SetProperty(ref _members, value);
    }

    /// <summary>Клієнт, який стоїть біля рецепції.</summary>
    public MemberListItem? Member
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
        if (Members.Count == 0)
        {
            Members = await _directory.GetAllAsync();
        }

        await ShowDayAsync();
    }

    private async Task ShowDayAsync()
    {
        var today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        var sessions = await _source.GetDayAsync(today);

        Sessions.Clear();
        foreach (var session in sessions)
        {
            Sessions.Add(new SessionRow(session.Id, session.Title.Value, Describe(session)));
        }
    }

    private static string Describe(ClassSession session)
    {
        var details = $"{session.Slot.Start:HH:mm}, вільно {session.FreePlaces} з {session.Capacity}";
        return session.Waitlist.Count == 0 ? details : $"{details}, у черзі {session.Waitlist.Count}";
    }

    private async Task BookAsync(SessionRow? row)
    {
        if (row is null || Member is null)
        {
            Message = ChooseMember;
            return;
        }

        var result = await _bookSession.ExecuteAsync(row.Id, Member.Id);
        Message = result.IsFailure
            ? result.Error.Message
            : result.Value switch
            {
                BookingOutcome.Waitlisted queue => $"{Member.Name}: місць немає, номер у черзі {queue.Position}.",
                _ => $"{Member.Name}: запис на «{row.Title}» є.",
            };
        await ShowDayAsync();
    }

    private async Task CancelAsync(SessionRow? row)
    {
        if (row is null || Member is null)
        {
            Message = ChooseMember;
            return;
        }

        var result = await _cancelBooking.ExecuteAsync(row.Id, Member.Id);
        Message = result.IsFailure
            ? result.Error.Message
            : result.Value == CancellationOutcome.Late
                ? $"{Member.Name}: пізнє скасування, менше ніж за дві години до початку."
                : $"{Member.Name}: запис на «{row.Title}» скасовано.";
        await ShowDayAsync();
    }
}
