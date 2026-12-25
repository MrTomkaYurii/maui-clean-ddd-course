namespace Shop.Domain;

public sealed record OrderLine(string Product, decimal Price, int Quantity);

public sealed record OrderPlaced(Guid OrderId, string Customer, decimal Total);

/// <summary>Корінь агрегата. Знає ціну й знижку, не знає ні банку, ні бази.</summary>
public sealed class Order
{
    public static readonly Refusal Empty = new("EmptyCart", "Кошик порожній.");
    private const decimal DiscountFrom = 2000;
    private const decimal DiscountRate = 0.05m;

    private Order(Guid id, string customer, IReadOnlyList<OrderLine> lines) =>
        (Id, Customer, Lines) = (id, customer, lines);

    public Guid Id { get; }
    public string Customer { get; }
    public IReadOnlyList<OrderLine> Lines { get; }
    public string? PaymentId { get; private set; }
    public List<object> Events { get; } = [];

    public decimal Total
    {
        get
        {
            var sum = Lines.Sum(l => l.Price * l.Quantity);
            return sum > DiscountFrom ? sum * (1 - DiscountRate) : sum;
        }
    }

    public static Outcome<Order> Create(string customer, IReadOnlyList<OrderLine> lines) =>
        lines.Count == 0 ? Empty : new Order(Guid.NewGuid(), customer, lines);

    public void MarkPaid(string paymentId)
    {
        PaymentId = paymentId;
        Events.Add(new OrderPlaced(Id, Customer, Total));
    }
}
