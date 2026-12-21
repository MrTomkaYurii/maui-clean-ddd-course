using GymBooking.Presentation.ViewModels.Startup;

namespace GymBooking.Maui.Views.Startup;

public partial class StartupPage : ViewModelPage
{
    private readonly StartupViewModel _viewModel;

    public StartupPage(StartupViewModel viewModel) : base(viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
    }

    /// <summary>Запуск ініціалізації: команда сама стежить, щоб вона відбулася лише раз.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartCommand.Execute(null);
    }
}
