namespace Cafe;

public sealed record Drink(string Name, decimal Price, string Kind, string Image);

public sealed class DrinkGroup(string name, IEnumerable<Drink> drinks) : List<Drink>(drinks)
{
    public string Name { get; } = name;
}

/// <summary>Меню кав'ярні. Його показують усі приклади.</summary>
public static class Menu
{
    public static Drink[] All { get; } =
    [
        new("Еспресо", 45, "Кава", "cup.png"),
        new("Капучино", 65, "Кава", "cup.png"),
        new("Лате", 70, "Кава", "cup.png"),
        new("Зелений чай", 40, "Чай", "tea.png"),
        new("Чай з м'ятою", 45, "Чай", "tea.png"),
        new("Медівник", 80, "Десерти", "cake.png"),
    ];

    public static Drink[] Short { get; } = All[..3];

    public static Drink[] Nothing { get; } = [];

    public static DrinkGroup[] Groups { get; } =
        [.. All.GroupBy(d => d.Kind).Select(g => new DrinkGroup(g.Key, g))];

    public static string[] Kinds { get; } = ["Кава", "Чай", "Десерти", "Без кофеїну", "З собою"];
}
