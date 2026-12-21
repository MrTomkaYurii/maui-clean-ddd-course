namespace GymBooking.Maui.Controls;

/// <summary>
/// Поле форми: підпис над полем, рамка, підказка або помилка під полем (лекція 6, розділ 2.6).
/// Помилка стоїть поруч із полем, якого стосується, а не в діалозі після натискання «Зберегти»:
/// людина бачить, що саме виправити, і не мусить запам'ятовувати текст повідомлення.
/// </summary>
[ContentProperty(nameof(Input))]
public sealed class FormField : ContentView
{
    public static readonly BindableProperty LabelProperty = BindableProperty.Create(
        nameof(Label), typeof(string), typeof(FormField), string.Empty, propertyChanged: OnChanged);

    public static readonly BindableProperty HintProperty = BindableProperty.Create(
        nameof(Hint), typeof(string), typeof(FormField), null, propertyChanged: OnChanged);

    public static readonly BindableProperty ErrorProperty = BindableProperty.Create(
        nameof(Error), typeof(string), typeof(FormField), null, propertyChanged: OnChanged);

    public static readonly BindableProperty InputProperty = BindableProperty.Create(
        nameof(Input), typeof(View), typeof(FormField), null, propertyChanged: OnChanged);

    private readonly Label _label = new() { FontSize = 14, FontAttributes = FontAttributes.Bold };
    private readonly Border _frame = new()
    {
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
        Padding = new Thickness(12, 0),
        MinimumHeightRequest = 52,
    };
    private readonly Label _note = new() { FontSize = 13 };

    public FormField()
    {
        Theme.SetColor(_frame, BackgroundColorProperty, "Surface");
        Content = new VerticalStackLayout { Spacing = 6, Children = { _label, _frame, _note } };

        // Підпис дублюється в описі поля, тож окремо його читати не треба.
        AutomationProperties.SetIsInAccessibleTree(_label, false);
        Update();
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string? Hint
    {
        get => (string?)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }

    public string? Error
    {
        get => (string?)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public View? Input
    {
        get => (View?)GetValue(InputProperty);
        set => SetValue(InputProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((FormField)bindable).Update();

    private void Update()
    {
        var hasError = !string.IsNullOrWhiteSpace(Error);
        _label.Text = Label;
        _frame.Content = Input;
        _frame.StrokeThickness = hasError ? 2 : 1;
        Theme.SetBrush(_frame, Border.StrokeProperty, hasError ? "Danger" : "OutlineStrong");

        _note.Text = hasError ? Error : Hint;
        _note.IsVisible = !string.IsNullOrWhiteSpace(_note.Text);
        Theme.SetColor(_note, Microsoft.Maui.Controls.Label.TextColorProperty, hasError ? "Danger" : "OnSurfaceVariant");
        Theme.SetColor(_label, Microsoft.Maui.Controls.Label.TextColorProperty, hasError ? "Danger" : "OnSurface");

        if (Input is not null)
        {
            // Читач екрана озвучує поле як «Телефон, поле введення» і помилку як підказку до нього.
            SemanticProperties.SetDescription(Input, Label);
            SemanticProperties.SetHint(Input, _note.Text ?? string.Empty);
        }
    }
}
