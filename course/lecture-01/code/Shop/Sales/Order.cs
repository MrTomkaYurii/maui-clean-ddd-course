using Shop.Common;

namespace Shop.Sales;

public enum OrderStatus { Draft, Placed, Shipped, Cancelled }

public sealed class Order(OrderId id, CustomerId customer) : Entity<OrderId>(id)
{
    public static readonly Money Limit = Money.Uah(20_000);

    private readonly List<OrderLine> _lines = [];
    private readonly List<IDomainEvent> _events = [];

    public CustomerId Customer { get; } = customer;
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public IReadOnlyList<IDomainEvent> Events => _events.AsReadOnly();
    public Money Total => _lines.Aggregate(Money.Uah(0), (sum, line) => sum.Add(line.Sum));

    public Result Add(ProductId product, Money price, int quantity)
    {
        if (Status != OrderStatus.Draft) return Result.Failure(OrderErrors.NotDraft);
        if (quantity <= 0) return Result.Failure(OrderErrors.BadQuantity);
        if (Total.Add(price.Times(quantity)).Amount > Limit.Amount)
            return Result.Failure(OrderErrors.OverLimit);

        var line = _lines.Find(l => l.Product == product && l.Price == price);
        if (line is null) _lines.Add(new OrderLine(product, price, quantity));
        else line.Increase(quantity);

        return Result.Success();
    }

    public Result Place(DateTimeOffset now)
    {
        if (Status != OrderStatus.Draft) return Result.Failure(OrderErrors.NotDraft);
        if (_lines.Count == 0) return Result.Failure(OrderErrors.Empty);

        Status = OrderStatus.Placed;
        _events.Add(new OrderPlaced(Id, Customer, Total, now));
        return Result.Success();
    }

    public Result Ship()
    {
        if (Status != OrderStatus.Placed) return Result.Failure(OrderErrors.NotPlaced);

        Status = OrderStatus.Shipped;
        return Result.Success();
    }

    public Result Cancel(DateTimeOffset now)
    {
        if (Status == OrderStatus.Shipped) return Result.Failure(OrderErrors.AlreadyShipped);
        if (Status == OrderStatus.Cancelled) return Result.Success();

        Status = OrderStatus.Cancelled;
        _events.Add(new OrderCancelled(Id, now));
        return Result.Success();
    }
}
