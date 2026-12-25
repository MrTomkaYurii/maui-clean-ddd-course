using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Common;
using GymBooking.Application.Membership.FreezeMembership;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>
/// Заморозка абонемента (UC-08): форма дії, а не створення. Скільки триває пауза, видно ще до збереження.
/// Чи дозволена вона, вирішує домен (BR-09): форма лише показує його відповідь.
/// </summary>
public sealed partial class FreezeMembershipViewModel : ViewModelBase, INavigationTarget
{
    private readonly ISender _sender;
    private readonly INavigator _navigator;
    private Guid _membershipId;

    public FreezeMembershipViewModel(
        ISender sender, INavigator navigator, TimeProvider time, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        Title = "Заморозити абонемент";
        MinimumDate = time.Today().ToDateTime(TimeOnly.MinValue);
        FromDate = MinimumDate;
        ToDate = MinimumDate.AddDays(6);
        State = PageState.Content;
    }

    public DateTime MinimumDate { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    public partial DateTime FromDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    public partial DateTime ToDate { get; set; }

    [ObservableProperty]
    public partial string? FormError { get; set; }

    /// <summary>«Пауза 7 днів: стільки ж днів додасться до строку абонемента».</summary>
    public string Summary
    {
        get
        {
            var days = (ToDate.Date - FromDate.Date).Days + 1;
            return days < 1
                ? "Останній день паузи раніший за перший."
                : $"Пауза {StudioFormat.Plural(days, "день", "дні", "днів")}: на стільки ж подовжиться строк абонемента.";
        }
    }

    public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.TryGetValue(Routes.MembershipIdParameter, out var value) && value is Guid id)
        {
            _membershipId = id;
        }
    }

    // Стара відмова стосувалася інших дат, тож після зміни вона вводить в оману.
    partial void OnFromDateChanged(DateTime value) => FormError = null;

    partial void OnToDateChanged(DateTime value) => FormError = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        FormError = null;
        var command = new FreezeMembership(
            _membershipId, DateOnly.FromDateTime(FromDate), DateOnly.FromDateTime(ToDate));
        var saved = await ExecuteAsync(
            async () => await _sender.SendAsync(command),
            error =>
            {
                FormError = error.Message;
                return Task.CompletedTask;
            });
        if (saved)
        {
            await Dialogs.ToastAsync($"Абонемент заморожено до {StudioFormat.ShortDate(command.To)}");
            await _navigator.GoBackAsync();
        }
    }
}
