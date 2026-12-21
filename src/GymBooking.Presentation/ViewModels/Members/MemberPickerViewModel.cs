using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>
/// Вибір клієнта для запису на заняття (UC-02). Запис на повне заняття — не помилка:
/// клієнт стає в лист очікування, і повідомлення прямо називає його позицію.
/// </summary>
public sealed partial class MemberPickerViewModel : MemberSearchViewModel, INavigationTarget
{
    private readonly INavigator _navigator;
    private Guid _sessionId;

    public MemberPickerViewModel(ISender sender, INavigator navigator, IDialogService dialogs, IErrorReporter errors)
        : base(sender, dialogs, errors)
    {
        _navigator = navigator;
        Title = "Кого записати?";
    }

    public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.TryGetValue(Routes.SessionIdParameter, out var value) && value is Guid id)
        {
            _sessionId = id;
        }
    }

    [RelayCommand]
    private async Task PickAsync(MemberRowViewModel member)
    {
        ArgumentNullException.ThrowIfNull(member);
        BookingOutcome? outcome = null;
        var booked = await ExecuteAsync(async () =>
        {
            var result = await Sender.SendAsync<BookSession, BookingOutcome>(new BookSession(_sessionId, member.Id));
            outcome = result.IsSuccess ? result.Value : null;
            return result;
        });
        if (!booked)
        {
            return;
        }

        await Dialogs.ToastAsync(outcome switch
        {
            BookingOutcome.Waitlisted w => $"Місць немає: {member.Name} у листі очікування, позиція {w.Position}",
            _ => $"{member.Name} записаний на заняття",
        });
        await _navigator.GoBackAsync();
    }
}
