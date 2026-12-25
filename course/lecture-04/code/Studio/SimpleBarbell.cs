namespace Studio;

/// <summary>Навчальна штанга: одне місце дорівнює одному диску. Stage показує етапи малювання.</summary>
public sealed class SimpleBarbell : GraphicsView, IDrawable
{
    public static readonly BindableProperty TotalProperty = BindableProperty.Create(
        nameof(Total), typeof(int), typeof(SimpleBarbell), 0, propertyChanged: Redraw);

    public static readonly BindableProperty FilledProperty = BindableProperty.Create(
        nameof(Filled), typeof(int), typeof(SimpleBarbell), 0, propertyChanged: Redraw);

    public SimpleBarbell() => Drawable = this;

    public int Total
    {
        get => (int)GetValue(TotalProperty);
        set => SetValue(TotalProperty, value);
    }

    public int Filled
    {
        get => (int)GetValue(FilledProperty);
        set => SetValue(FilledProperty, value);
    }

    public int Stage { get; set; } = 4;

    public void Draw(ICanvas canvas, RectF area)
    {
        const float plate = 14, gap = 2;
        var middle = area.Center.Y;
        var inner = ((Total + 1) / 2 * (plate + gap)) + 12;  // відстань від краю до замка

        canvas.FillColor = Color.FromArgb("#4C5C56");
        canvas.FillRoundedRectangle(area.X, middle - 2, area.Width, 4, 2);  // 1. гриф
        if (Stage == 1) return;

        canvas.FillRectangle(area.X + inner, middle - 8, 4, 16);  // 2. замки
        canvas.FillRectangle(area.Right - inner - 4, middle - 8, 4, 16);
        if (Stage == 2) return;

        for (var i = 0; i < Total; i++)  // 3. диски
        {
            var step = ((i / 2) + 1) * (plate + gap);
            var x = i % 2 == 0 ? area.X + inner - step : area.Right - inner + step - plate;
            var taken = Stage > 3 && i < Filled;  // 4. зайняті

            var color = Filled == Total ? "#C8102E" : "#2E8B57";  // повне: червоне

            canvas.FillColor = Color.FromArgb(taken ? color : "#FFFFFF");
            canvas.FillRoundedRectangle(x, area.Y + 1, plate, area.Height - 2, 3);
            canvas.StrokeColor = Color.FromArgb("#6B7B75");
            canvas.DrawRoundedRectangle(x, area.Y + 1, plate, area.Height - 2, 3);
        }
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) =>
        ((SimpleBarbell)bindable).Invalidate();
}
