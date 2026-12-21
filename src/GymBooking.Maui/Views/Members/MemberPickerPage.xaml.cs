using GymBooking.Presentation.ViewModels.Members;

namespace GymBooking.Maui.Views.Members;

public partial class MemberPickerPage : ViewModelPage
{
    public MemberPickerPage(MemberPickerViewModel viewModel) : base(viewModel) => InitializeComponent();
}
