using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Common;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>Готовий план абонемента. Студія продає кілька стандартних, тож форма пропонує вибір, а не порожні поля.</summary>
public sealed record PlanOption(string Name, int? Visits, int DurationDays, TimeOnly? StartsBefore = null)
{
    /// <summary>«8 візитів за 30 днів, лише на заняття до 12:00»: числівник узгоджено зі словом.</summary>
    public string Description => StartsBefore is TimeOnly time
        ? $"{VisitsText}, лише на заняття до {time:HH\\:mm}"
        : VisitsText;

    public bool HasVisitLimit => Visits is not null;

    public int VisitCount => Visits ?? 0;

    private string VisitsText => Visits is int v
        ? $"{StudioFormat.Plural(v, "візит", "візити", "візитів")} за {Days}"
        : $"Без обмеження візитів, {Days}";

    private string Days => StudioFormat.Plural(DurationDays, "день", "дні", "днів");
}

/// <summary>Оформлення абонемента (UC-07). Перетин з чинним абонементом (BR-10) показується над кнопкою.</summary>
public sealed partial class PurchaseMembershipViewModel : ViewModelBase, INavigationTarget
{
    private readonly ISender _sender;
    private readonly INavigator _navigator;
    private Guid _memberId;

    public PurchaseMembershipViewModel(
        ISender sender, INavigator navigator, TimeProvider time, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        Title = "Новий абонемент";
        MinimumDate = time.Today().ToDateTime(TimeOnly.MinValue);
        StartDate = MinimumDate;
        SelectedPlan = Plans[1];
        State = PageState.Content;
    }

    public IReadOnlyList<PlanOption> Plans { get; } =
    [
        new("Разовий", 1, 7),
        new("Стандарт", 8, 30),
        new("Активний", 12, 30),
        new("Безліміт", null, 30),
        new("Ранковий", 8, 30, new TimeOnly(12, 0)),
    ];

    [ObservableProperty]
    public partial PlanOption SelectedPlan { get; set; }

    public DateTime MinimumDate { get; }

    [ObservableProperty]
    public partial DateTime StartDate { get; set; }

    [ObservableProperty]
    public partial string? FormError { get; set; }

    public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.TryGetValue(Routes.MemberIdParameter, out var value) && value is Guid id)
        {
            _memberId = id;
        }
    }

    [RelayCommand]
    private void SelectPlan(PlanOption plan) => SelectedPlan = plan;

    [RelayCommand]
    private async Task SaveAsync()
    {
        FormError = null;
        var plan = SelectedPlan;
        var command = new PurchaseMembership(
            _memberId, plan.Name, plan.Visits, plan.DurationDays, DateOnly.FromDateTime(StartDate), plan.StartsBefore);
        var saved = await ExecuteAsync(
            async () => await _sender.SendAsync<PurchaseMembership, MembershipId>(command),
            error =>
            {
                FormError = error.Message;
                return Task.CompletedTask;
            });
        if (saved)
        {
            await Dialogs.ToastAsync($"Абонемент «{plan.Name}» оформлено");
            await _navigator.GoBackAsync();
        }
    }
}
