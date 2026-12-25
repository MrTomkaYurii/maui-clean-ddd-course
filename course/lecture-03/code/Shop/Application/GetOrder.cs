using Shop.Domain;

namespace Shop.Application;

/// <summary>Запит: питання без наслідків.</summary>
public sealed record GetOrder(Guid Id);

/// <summary>DTO: рівно те, що малює екран «Ваше замовлення».</summary>
public sealed record OrderView(Guid Id, string Customer, decimal Total, int Pieces);

public sealed class GetOrderHandler(IOrders orders)
{
    public async Task<OrderView?> HandleAsync(GetOrder query, CancellationToken ct = default) =>
        await orders.FindAsync(query.Id, ct) is { } order
            ? new OrderView(order.Id, order.Customer, order.Total, order.Lines.Sum(l => l.Quantity))
            : null;
}
