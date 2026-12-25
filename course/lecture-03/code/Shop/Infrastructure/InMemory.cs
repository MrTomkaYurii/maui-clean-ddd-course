using Shop.Application;
using Shop.Domain;

namespace Shop.Infrastructure;

/// <summary>Адаптер: сховище в пам'яті. Зміни видно лише після SaveAsync.</summary>
public sealed class InMemoryOrders : IOrders, IUnitOfWork
{
    private readonly Dictionary<Guid, Order> _saved = [];
    private readonly List<Order> _added = [];

    public int Saves { get; private set; }

    public Task<Order?> FindAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_saved.GetValueOrDefault(id));

    public void Add(Order order) => _added.Add(order);

    public Task SaveAsync(CancellationToken ct = default)
    {
        foreach (var order in _added) _saved.Add(order.Id, order);
        _added.Clear();
        Saves++;
        return Task.CompletedTask;
    }
}

/// <summary>Адаптер банку для розробки: відмовляє картці «empty».</summary>
public sealed class SandboxPayments : IPayments
{
    public Task<string?> ChargeAsync(Guid orderId, decimal amount, string cardToken,
        CancellationToken ct = default) =>
        Task.FromResult(cardToken == "empty" ? null : $"pay-{amount:0}");
}
