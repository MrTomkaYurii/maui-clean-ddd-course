namespace Shop.Domain;

/// <summary>Репозиторій: замовлення ніби лежать у колекції.</summary>
public interface IOrders
{
    Task<Order?> FindAsync(Guid id, CancellationToken ct = default);
    void Add(Order order);
}
