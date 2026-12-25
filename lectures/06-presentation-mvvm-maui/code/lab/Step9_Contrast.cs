namespace GymBooking.Screens.Lab.Step9;

/// <summary>Контраст двох кольорів за WCAG 2.2: від 1 (однакові) до 21 (чорний на білому).</summary>
public static class Contrast
{
    public static double Ratio(string first, string second)
    {
        var (a, b) = (Luminance(first), Luminance(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    public static double Luminance(string hex)
    {
        var channels = new[] { 1, 3, 5 }
            .Select(i => Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0)
            .Select(c => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4))
            .ToArray();
        return 0.2126 * channels[0] + 0.7152 * channels[1] + 0.0722 * channels[2];
    }
}

public class ContrastTests
{
    [Theory]
    [InlineData("#000000", "#FFFFFF", 21.0)]
    [InlineData("#9AA5A1", "#FFFFFF", 2.54)]       // «красивий сірий» з макета
    [InlineData("#4C5C56", "#FFFFFF", 7.06)]       // OnSurfaceVariant
    [InlineData("#17614F", "#FFFFFF", 7.34)]       // Primary
    public void Known_pairs(string text, string background, double expected) =>
        Contrast.Ratio(text, background).ShouldBe(expected, tolerance: 0.01);

    [Fact]
    public void Pretty_grey_is_not_readable() =>
        Contrast.Ratio("#9AA5A1", "#FFFFFF").ShouldBeLessThan(4.5);
}
