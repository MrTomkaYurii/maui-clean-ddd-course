namespace Shop.Sales;

/// Слухач події: нараховує бонуси за оформлене замовлення.
public sealed class Points
{
    private readonly HashSet<OrderId> _seen = [];

    public int Balance { get; private set; }

    public void When(OrderPlaced e)
    {
        if (!_seen.Add(e.Order)) return;
        Balance += (int)(e.Total.Amount / 100);
    }
}
