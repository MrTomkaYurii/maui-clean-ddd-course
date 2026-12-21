namespace GymBooking.Maui.Controls;

/// <summary>Доступ до колірних токенів з коду елементів керування, з урахуванням світлої і темної теми.</summary>
internal static class Theme
{
    public static Color Light(string token) => Lookup(token + "Light");

    public static Color Dark(string token) => Lookup(token + "Dark");

    /// <summary>Встановлює колір властивості так, щоб він змінювався разом із темою системи.</summary>
    public static void SetColor(BindableObject target, BindableProperty property, string token) =>
        target.SetAppThemeColor(property, Light(token), Dark(token));

    /// <summary>Те саме для властивостей типу Brush (наприклад, Border.Stroke).</summary>
    public static void SetBrush(BindableObject target, BindableProperty property, string token) =>
        target.SetAppTheme<Brush>(property, new SolidColorBrush(Light(token)), new SolidColorBrush(Dark(token)));

    private static Color Lookup(string key) =>
        Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : Colors.Gray;
}
