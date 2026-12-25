namespace Cafe.Pages;

/// <summary>Той самий екран, що й HelloPage, лише без XAML.</summary>
public sealed class HelloCodePage : ContentPage
{
    public HelloCodePage()
    {
        var count = 0;
        var label = new Label { Text = "Ще не замовляли" };
        var button = new Button { Text = "Замовити" };
        button.Clicked += (_, _) => label.Text = $"Замовлено: {++count}";

        Content = new VerticalStackLayout
        {
            Padding = 16,
            Spacing = 12,
            Children = { new Label { Text = "Капучино", FontSize = 28 }, label, button },
        };
    }
}
