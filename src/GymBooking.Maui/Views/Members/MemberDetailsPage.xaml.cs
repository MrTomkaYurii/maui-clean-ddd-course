using GymBooking.Presentation.ViewModels.Members;

namespace GymBooking.Maui.Views.Members;

public partial class MemberDetailsPage : ViewModelPage
{
    public MemberDetailsPage(MemberDetailsViewModel viewModel) : base(viewModel) => InitializeComponent();
}
