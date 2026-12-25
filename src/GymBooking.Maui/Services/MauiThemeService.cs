using GymBooking.Presentation.Services;

namespace GymBooking.Maui.Services;

/// <summary>
/// Вибір теми зберігається в Preferences (маленьке сховище «ключ — значення», лекція 4, розділ 4.20): заводити для одного
/// налаштування таблицю в базі немає сенсу. Кольори перемикає AppThemeBinding у стилях.
/// </summary>
internal sealed class MauiThemeService : IThemeService
{
    private const string Key = "theme";

    public ThemeChoice Current =>
        Enum.TryParse<ThemeChoice>(Preferences.Default.Get(Key, nameof(ThemeChoice.System)), out var choice)
            ? choice
            : ThemeChoice.System;

    public void Apply(ThemeChoice choice)
    {
        Preferences.Default.Set(Key, choice.ToString());
        if (Microsoft.Maui.Controls.Application.Current is { } app)
        {
            app.UserAppTheme = choice switch
            {
                ThemeChoice.Light => AppTheme.Light,
                ThemeChoice.Dark => AppTheme.Dark,
                _ => AppTheme.Unspecified,
            };
        }
    }
}
