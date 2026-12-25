using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.GetMemberProfile;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.ViewModels.Schedule;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>Картка клієнта: контакти і абонементи, від найновішого.</summary>
public sealed partial class MemberDetailsViewModel(
    ISender sender,
    INavigator navigator,
    TimeProvider time,
    IDialogService dialogs,
    IErrorReporter errors) : ViewModelBase(dialogs, errors), INavigationTarget, IPageLifecycle
{
    private Guid _memberId;

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RegisteredText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMemberships), nameof(HasUsableMembership), nameof(MembershipHint))]
    public partial IReadOnlyList<MembershipCardViewModel> Memberships { get; set; } = [];

    public bool HasMemberships => Memberships.Count > 0;

    /// <summary>Без чинного абонемента клієнта не можна записати на заняття (BR-07): екран попереджає про це.</summary>
    public bool HasUsableMembership => Memberships.Any(m => m.IsUsable);

    /// <summary>
    /// Чому клієнта зараз не записати. Для замороженого абонемента порада інша: новий перетнувся б
    /// з ним у часі, і домен відмовив би (BR-10).
    /// </summary>
    public string? MembershipHint =>
        HasUsableMembership ? null
        : Memberships.Any(m => m.Status == MembershipStatus.Frozen)
            ? "Абонемент заморожено. Записати клієнта на заняття можна буде після паузи."
            : "Немає чинного абонемента, тож записати клієнта на заняття не вийде. Оформіть новий абонемент.";

    public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.TryGetValue(Routes.MemberIdParameter, out var value) && value is Guid id)
        {
            _memberId = id;
        }
    }

    [RelayCommand]
    private Task AppearingAsync() => LoadAsync(showSpinner: string.IsNullOrEmpty(Name));

    [RelayCommand]
    private Task RetryAsync() => LoadAsync(showSpinner: true);

    [RelayCommand]
    private Task PurchaseAsync() => navigator.GoToAsync(Routes.PurchaseMembership, new Dictionary<string, object>
    {
        [Routes.MemberIdParameter] = _memberId,
    });

    [RelayCommand]
    private Task FreezeAsync(MembershipCardViewModel membership) => navigator.GoToAsync(Routes.FreezeMembership, new Dictionary<string, object>
    {
        [Routes.MembershipIdParameter] = membership.Id,
    });

    private Task LoadAsync(bool showSpinner) => LoadPageAsync(async () =>
    {
        var profile = await sender.QueryAsync<GetMemberProfile, MemberProfileDto>(new GetMemberProfile(_memberId));
        if (profile.IsFailure)
        {
            return profile;
        }

        var memberships = await sender.QueryAsync<GetMemberMemberships, IReadOnlyList<MembershipDto>>(
            new GetMemberMemberships(_memberId));
        if (memberships.IsFailure)
        {
            return memberships;
        }

        Name = Title = profile.Value.Name;
        Phone = PhoneFormat.Pretty(profile.Value.Phone);
        RegisteredText = "Клієнт з " + StudioFormat.ShortDate(DateOnly.FromDateTime(time.ToStudio(profile.Value.RegisteredAt).DateTime));
        Memberships = memberships.Value.Select(m => new MembershipCardViewModel(m)).ToList();
        State = PageState.Content;
        return memberships;
    }, showSpinner);
}
