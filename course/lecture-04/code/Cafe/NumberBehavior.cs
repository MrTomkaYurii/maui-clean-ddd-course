namespace Cafe;

/// <summary>Фарбує текст поля, якщо в ньому не число. Працює з будь-яким Entry.</summary>
public sealed class NumberBehavior : Behavior<Entry>
{
    protected override void OnAttachedTo(Entry entry)
    {
        entry.TextChanged += Check;
        Paint(entry);
    }

    protected override void OnDetachingFrom(Entry entry) => entry.TextChanged -= Check;

    private static void Check(object? sender, TextChangedEventArgs e) => Paint((Entry)sender!);

    private static void Paint(Entry entry) =>
        entry.TextColor = int.TryParse(entry.Text, out _) ? Colors.Black : Colors.Firebrick;
}
