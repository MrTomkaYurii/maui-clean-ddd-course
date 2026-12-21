using CommunityToolkit.Mvvm.Input;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>Вкладка «Клієнти»: пошук, реєстрація нового клієнта, перехід до картки клієнта.</summary>
public sealed partial class MembersViewModel : MemberSearchViewModel
{
    private readonly INavigator _navigator;

    public MembersViewModel(ISender sender, INavigator navigator, IDialogService dialogs, IErrorReporter errors)
        : base(sender, dialogs, errors)
    {
        _navigator = navigator;
        Title = "Клієнти";
    }

    [RelayCommand]
    private Task RegisterAsync() => _navigator.GoToAsync(Routes.RegisterMember);

    [RelayCommand]
    private Task OpenMemberAsync(MemberRowViewModel member)
    {
        ArgumentNullException.ThrowIfNull(member);
        return _navigator.GoToAsync(Routes.MemberDetails, new Dictionary<string, object>
        {
            [Routes.MemberIdParameter] = member.Id,
        });
    }
}
