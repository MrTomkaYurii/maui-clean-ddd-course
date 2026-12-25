namespace GymBooking.Steps.Step25;

/// <summary>Result на двадцять рядків: або значення, або текст помилки.</summary>
public sealed class SmallResult<T>
{
    private readonly T? _value;

    private SmallResult(T? value, string? error)
    {
        _value = value;
        Error = error;
    }

    public string? Error { get; }

    public bool IsSuccess => Error is null;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Значення немає: {Error}");

    public static SmallResult<T> Ok(T value) => new(value, null);

    public static SmallResult<T> Fail(string error) => new(default, error);
}
