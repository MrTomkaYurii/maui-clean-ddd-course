using System.Windows.Input;
using GymBooking.Presentation.ViewModels;

namespace GymBooking.Maui.Controls;

/// <summary>
/// Панель станів екрана: завантаження, порожньо, помилка (лекція 6, розділ 2.6).
/// Кожен екран зі списком проходить ці стани, і вони мають виглядати однаково по всьому застосунку.
/// Панель стоїть поверх вмісту і зникає, коли <see cref="State"/> дорівнює <see cref="PageState.Content"/>.
/// </summary>
public sealed class StatePanel : ContentView
{
    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(PageState), typeof(StatePanel), PageState.Content, propertyChanged: OnChanged);

    public static readonly BindableProperty ErrorTextProperty = BindableProperty.Create(
        nameof(ErrorText), typeof(string), typeof(StatePanel), string.Empty, propertyChanged: OnChanged);

    public static readonly BindableProperty EmptyTextProperty = BindableProperty.Create(
        nameof(EmptyText), typeof(string), typeof(StatePanel), string.Empty, propertyChanged: OnChanged);

    public static readonly BindableProperty LoadingTextProperty = BindableProperty.Create(
        nameof(LoadingText), typeof(string), typeof(StatePanel), "Завантаження…", propertyChanged: OnChanged);

    public static readonly BindableProperty RetryCommandProperty = BindableProperty.Create(
        nameof(RetryCommand), typeof(ICommand), typeof(StatePanel), propertyChanged: OnChanged);

    public static readonly BindableProperty EmptyActionTextProperty = BindableProperty.Create(
        nameof(EmptyActionText), typeof(string), typeof(StatePanel), string.Empty, propertyChanged: OnChanged);

    public static readonly BindableProperty EmptyActionCommandProperty = BindableProperty.Create(
        nameof(EmptyActionCommand), typeof(ICommand), typeof(StatePanel), propertyChanged: OnChanged);

    private readonly ActivityIndicator _spinner = new() { WidthRequest = 40, HeightRequest = 40 };
    private readonly Border _badge;
    private readonly Label _badgeText = new() { FontSize = 28, FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Label _message = new() { HorizontalTextAlignment = TextAlignment.Center, MaximumWidthRequest = 320 };
    private readonly Button _action = new() { HorizontalOptions = LayoutOptions.Center };

    public StatePanel()
    {
        _badge = new Border
        {
            WidthRequest = 64,
            HeightRequest = 64,
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 32 },
            HorizontalOptions = LayoutOptions.Center,
            Content = _badgeText,
        };

        // Значок у колі декоративний: зміст несе повідомлення під ним.
        AutomationProperties.SetExcludedWithChildren(_badge, true);
        _message.SetDynamicResource(StyleProperty, "Secondary");
        _message.FontSize = 16;

        Content = new VerticalStackLayout
        {
            Spacing = 16,
            Padding = new Thickness(32),
            VerticalOptions = LayoutOptions.Center,
            Children = { _spinner, _badge, _message, _action },
        };

        Theme.SetColor(this, BackgroundColorProperty, "Background");
        Update();
    }

    public PageState State
    {
        get => (PageState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public string ErrorText
    {
        get => (string)GetValue(ErrorTextProperty);
        set => SetValue(ErrorTextProperty, value);
    }

    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    public string LoadingText
    {
        get => (string)GetValue(LoadingTextProperty);
        set => SetValue(LoadingTextProperty, value);
    }

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    public string EmptyActionText
    {
        get => (string)GetValue(EmptyActionTextProperty);
        set => SetValue(EmptyActionTextProperty, value);
    }

    public ICommand? EmptyActionCommand
    {
        get => (ICommand?)GetValue(EmptyActionCommandProperty);
        set => SetValue(EmptyActionCommandProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((StatePanel)bindable).Update();

    private void Update()
    {
        var state = State;
        IsVisible = state != PageState.Content;
        _spinner.IsVisible = _spinner.IsRunning = state == PageState.Loading;
        _badge.IsVisible = state is PageState.Empty or PageState.Error;

        switch (state)
        {
            case PageState.Loading:
                _message.Text = LoadingText;
                _action.IsVisible = false;
                break;

            case PageState.Empty:
                _badgeText.Text = "○";
                Theme.SetColor(_badge, BackgroundColorProperty, "SurfaceVariant");
                Theme.SetColor(_badgeText, Label.TextColorProperty, "OnSurfaceVariant");
                _message.Text = EmptyText;
                ShowAction(EmptyActionText, EmptyActionCommand);
                break;

            case PageState.Error:
                _badgeText.Text = "!";
                Theme.SetColor(_badge, BackgroundColorProperty, "DangerContainer");
                Theme.SetColor(_badgeText, Label.TextColorProperty, "OnDangerContainer");
                _message.Text = ErrorText;
                ShowAction("Спробувати ще раз", RetryCommand);
                if (!string.IsNullOrEmpty(ErrorText))
                {
                    // Помилка з'являється без дії людини, тож читач екрана має її озвучити сам.
                    SemanticScreenReader.Announce(ErrorText);
                }

                break;
        }
    }

    private void ShowAction(string text, ICommand? command)
    {
        _action.Text = text;
        _action.Command = command;
        _action.IsVisible = command is not null && !string.IsNullOrEmpty(text);
    }
}
