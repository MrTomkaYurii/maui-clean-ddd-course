namespace Cafe.Pages;

public sealed class CakePage : ContentPage
{
    public CakePage()
    {
        Title = "Десерти";
        Content = new Image { Source = "cake.png", HeightRequest = 120 };
    }
}

public sealed class AboutPage : ContentPage
{
    public AboutPage()
    {
        Title = "Про нас";
        Content = new Image { Source = "terrace.png" };
    }
}

/// <summary>Стек сторінок: меню, поверх нього напій.</summary>
public sealed class StackDemoPage : NavigationPage
{
    public StackDemoPage() : base(new CupPage("Меню", "cup.png"))
    {
        BarBackgroundColor = Color.FromArgb("#6F4E37");
        BarTextColor = Colors.White;
        Loaded += async (_, _) => await PushAsync(new CupPage("Капучино", "cup.png"));
    }
}

public sealed class TabbedDemoPage : TabbedPage
{
    public TabbedDemoPage()
    {
        BarBackgroundColor = Color.FromArgb("#6F4E37");
        BarTextColor = Colors.White;
        Children.Add(new CupPage("Кава", "cup.png"));
        Children.Add(new CupPage("Чай", "tea.png"));
        Children.Add(new CupPage("Десерти", "cake.png"));
    }
}

/// <summary>Модальна сторінка закриває все й чекає на відповідь.</summary>
public sealed class ModalDemoPage : ContentPage
{
    public ModalDemoPage()
    {
        Loaded += async (_, _) =>
        {
            var close = new Button { Text = "Готово" };
            var modal = new CupPage("Ваше замовлення", "cup.png", close);
            close.Clicked += async (_, _) => await Navigation.PopModalAsync();
            await Navigation.PushModalAsync(modal, animated: false);
        };
    }
}
