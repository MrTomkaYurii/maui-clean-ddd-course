using GymBooking.Presentation.ViewModels.Members;

namespace GymBooking.Maui.Views.Members;

public partial class RegisterMemberPage : ViewModelPage
{
    public RegisterMemberPage(RegisterMemberViewModel viewModel) : base(viewModel) => InitializeComponent();

    /// <summary>Форма з одним завданням: курсор одразу в першому полі, клавіатура відкрита.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Dispatcher.Dispatch(() => NameEntry.Focus());
    }
}
