namespace Shop.Domain;

public sealed record Refusal(string Code, string Message);

/// <summary>Відповідь, яка є або значенням, або відмовою (лекція 1).</summary>
public readonly record struct Outcome<T>(T? Value, Refusal? Refusal)
{
    public bool IsOk => Refusal is null;
    public static implicit operator Outcome<T>(T value) => new(value, null);
    public static implicit operator Outcome<T>(Refusal refusal) => new(default, refusal);
}
