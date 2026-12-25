namespace Shop.Solid;

// O. Новий спосіб доставки додається новим класом, а не новою гілкою.
public interface IShipping
{
    string Name { get; }
    decimal Cost(decimal weightKg);
}

public sealed class Courier : IShipping
{
    public string Name => "кур'єр";
    public decimal Cost(decimal weightKg) => 90 + 10 * weightKg;
}

public sealed class Pickup : IShipping
{
    public string Name => "самовивіз";
    public decimal Cost(decimal weightKg) => 0;
}

public static class ShippingMenu
{
    public static IShipping Cheapest(IEnumerable<IShipping> options, decimal weightKg) =>
        options.MinBy(o => o.Cost(weightKg))
            ?? throw new InvalidOperationException("Немає жодного способу доставки.");
}
