namespace Cafe.Controls;

public partial class DrinkCard : ContentView
{
    public static readonly BindableProperty DrinkNameProperty =
        BindableProperty.Create(nameof(DrinkName), typeof(string), typeof(DrinkCard), "");

    public static readonly BindableProperty PriceProperty =
        BindableProperty.Create(nameof(Price), typeof(decimal), typeof(DrinkCard), 0m);

    public DrinkCard() => InitializeComponent();

    public string DrinkName
    {
        get => (string)GetValue(DrinkNameProperty);
        set => SetValue(DrinkNameProperty, value);
    }

    public decimal Price
    {
        get => (decimal)GetValue(PriceProperty);
        set => SetValue(PriceProperty, value);
    }
}
