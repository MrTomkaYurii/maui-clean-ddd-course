using GymBooking.Maui.Converters;

namespace GymBooking.Maui.Controls;

/// <summary>
/// Штанга: скільки місць зайнято або скільки візитів лишилося (лекція 4, розділ 4.18). Одне місце — один диск на грифі.
/// Диски навішуються від середини назовні, по черзі ліворуч і праворуч, як у залі. Порожні місця
/// позначено контуром, тож місткість видно ще до першого запису.
/// Штанга лише показує число наочно: те саме завжди написано поруч текстом, тому читач екрана її пропускає.
/// </summary>
public sealed class BarbellView : GraphicsView, IDrawable
{
    public static readonly BindableProperty TotalProperty = BindableProperty.Create(
        nameof(Total), typeof(int), typeof(BarbellView), 0, propertyChanged: OnChanged);

    public static readonly BindableProperty FilledProperty = BindableProperty.Create(
        nameof(Filled), typeof(int), typeof(BarbellView), 0, propertyChanged: OnChanged);

    public static readonly BindableProperty StatusProperty = BindableProperty.Create(
        nameof(Status), typeof(object), typeof(BarbellView), null, propertyChanged: OnChanged);

    public BarbellView()
    {
        Drawable = this;
        HeightRequest = 40;
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
        WatchTheme();
    }

    /// <summary>Скільки дисків уміщує гриф: місткість заняття або візити в абонементі.</summary>
    public int Total
    {
        get => (int)GetValue(TotalProperty);
        set => SetValue(TotalProperty, value);
    }

    /// <summary>Скільки дисків уже навішено.</summary>
    public int Filled
    {
        get => (int)GetValue(FilledProperty);
        set => SetValue(FilledProperty, value);
    }

    /// <summary>Статус із ViewModel. Колір дисків бере той самий <see cref="ToneConverter"/>, що й підпис.</summary>
    public object? Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        const float gap = 2;
        const float collar = 4;
        var middle = area.Center.Y;
        var perSide = (Total + 1) / 2;

        // Диски займають не більше 40 % ширини з кожного боку, щоб між ними завжди лишався гриф.
        var plate = perSide == 0 ? 0 : Math.Clamp((area.Width * 0.4f / perSide) - gap, 2, 14);

        canvas.FillColor = Theme.Now("Bar");
        canvas.FillRoundedRectangle(area.X, middle - 2, area.Width, 4, 2);

        // Замки стоять на такій відстані від краю, щоб повний гриф закінчувався біля торця.
        var inner = (perSide * (plate + gap)) + 12;
        canvas.FillRectangle(area.X + inner, middle - 8, collar, 16);
        canvas.FillRectangle(area.Right - inner - collar, middle - 8, collar, 16);

        var color = Theme.Now(PlateOf(Status));
        for (var i = 0; i < Total; i++)
        {
            var step = ((i / 2) + 1) * (plate + gap);
            var x = i % 2 == 0 ? area.X + inner - step : area.Right - inner + step - plate;
            if (i < Filled)
            {
                canvas.FillColor = color;
                canvas.FillRoundedRectangle(x, area.Y, plate, area.Height, Math.Min(3, plate / 2));
            }
            else
            {
                // Спершу зафарбовуємо тлом, щоб гриф не просвічував крізь порожнє місце.
                canvas.FillColor = Theme.Now("Background");
                canvas.FillRoundedRectangle(x, area.Y, plate, area.Height, Math.Min(3, plate / 2));
                canvas.StrokeColor = Theme.Now("OutlineStrong");
                canvas.StrokeSize = 1;
                canvas.DrawRoundedRectangle(x + 0.5f, area.Y + 0.5f, plate - 1, area.Height - 1, Math.Min(3, plate / 2));
            }
        }
    }

    /// <summary>Кольори дисків важкої атлетики: зелений 10 кг, синій 20 кг, червоний 25 кг. Найважчий означає «місць немає».</summary>
    private static string PlateOf(object? status) => ToneConverter.ToneOf(status) switch
    {
        "Success" => "PlateGreen",
        "Info" => "PlateBlue",
        "Danger" => "PlateRed",
        _ => "PlateIron",
    };

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((BarbellView)bindable).Invalidate();

    // Рисунок не прив'язаний до AppThemeBinding, тож після зміни теми його треба перемалювати.
    private void WatchTheme()
    {
        Loaded += (_, _) => Microsoft.Maui.Controls.Application.Current!.RequestedThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => Microsoft.Maui.Controls.Application.Current!.RequestedThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
