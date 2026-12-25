namespace Forecast.Core;

/// <summary>Різні біди вимагають різних порад.</summary>
public enum Trouble
{
    /// <summary>Не дійшло. Можна спокійно повторити.</summary>
    Offline,

    /// <summary>Могло дійти. Повторювати наосліп не можна.</summary>
    Unknown,

    /// <summary>Сервер зрозумів і відмовив: поле, правило, відсутній об'єкт.</summary>
    Refused,

    /// <summary>Треба увійти ще раз.</summary>
    SignedOut,

    /// <summary>Сервер зламався. Людина тут ні до чого.</summary>
    Server,
}

public sealed record Failure(Trouble Kind, string Text, string? Code = null);

/// <summary>Або значення, або причина, чому його немає.</summary>
public readonly record struct Answer<T>(T? Value, Failure? Failure)
{
    public bool IsSuccess => Failure is null;

    public static implicit operator Answer<T>(T value) => new(value, null);

    public static implicit operator Answer<T>(Failure failure) => new(default, failure);
}
