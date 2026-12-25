namespace Shop.Sales;

/// Запитання Продажів, поставлене їхньою мовою.
public interface IStock
{
    bool IsAvailable(ProductId product, int quantity);
}
