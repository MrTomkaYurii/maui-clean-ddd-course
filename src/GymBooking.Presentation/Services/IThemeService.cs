namespace GymBooking.Presentation.Services;

/// <summary>Вигляд застосунку: як у системі, завжди світлий або завжди темний.</summary>
public enum ThemeChoice
{
    System,
    Light,
    Dark,
}

/// <summary>Порт вибору теми. Де зберігається вибір і як він застосовується, знає лише проєкт MAUI.</summary>
public interface IThemeService
{
    ThemeChoice Current { get; }

    /// <summary>Застосовує тему одразу і запам'ятовує її до наступного запуску.</summary>
    void Apply(ThemeChoice choice);
}

/// <summary>Пункт списку тем: значення для коду і назва для людини.</summary>
public sealed record ThemeOption(ThemeChoice Choice, string Name)
{
    public static IReadOnlyList<ThemeOption> All { get; } =
    [
        new(ThemeChoice.System, "Як у системі"),
        new(ThemeChoice.Light, "Світла"),
        new(ThemeChoice.Dark, "Темна"),
    ];
}
