using Forecast.Core;

namespace Forecast.App;

public partial class ForecastPage : ContentPage
{
    public ForecastPage(ForecastViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        Loaded += (_, _) => viewModel.LoadCommand.Execute(null);
    }
}
