namespace Cafe.Pages;

/// <summary>Проста сторінка з назвою й малюнком: наповнення для прикладів навігації.</summary>
public sealed class CupPage : ContentPage
{
    public CupPage() : this("Меню", "cup.png")
    {
    }

    public CupPage(string title, string image, View? extra = null)
    {
        Title = title;
        IconImageSource = image;
        Content = new VerticalStackLayout
        {
            Padding = 24,
            Spacing = 16,
            Children =
            {
                new Image { Source = image, HeightRequest = 120 },
                new Label { Text = title, FontSize = 26, HorizontalOptions = LayoutOptions.Center },
            },
        };
        if (extra is not null)
        {
            ((VerticalStackLayout)Content).Add(extra);
        }
    }
}
