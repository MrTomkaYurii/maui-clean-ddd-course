namespace Cafe.Controls;

/// <summary>Малює чашку, наповнену на задану частку.</summary>
public sealed class CupDrawable : IDrawable
{
    public float Level { get; set; } = 0.6f;

    public void Draw(ICanvas canvas, RectF area)
    {
        var cup = new RectF(area.X + 4, area.Y + 4, area.Width - 8, area.Height - 8);
        var coffee = cup.Height * Level;

        canvas.FillColor = Color.FromArgb("#6F4E37");
        canvas.FillRectangle(cup.X, cup.Bottom - coffee, cup.Width, coffee);

        canvas.StrokeColor = Color.FromArgb("#2B211B");
        canvas.StrokeSize = 4;
        canvas.DrawRoundedRectangle(cup, 8);
    }
}
