using GymBooking.Presentation.ViewModels.Startup;

namespace GymBooking.Maui.Views.Startup;

public partial class SignInPage : ViewModelPage
{
    public SignInPage(SignInViewModel viewModel) : base(viewModel) => InitializeComponent();
}
