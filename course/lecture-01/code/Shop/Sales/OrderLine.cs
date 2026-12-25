namespace Shop.Sales;

public sealed class OrderLine
{
    internal OrderLine(ProductId product, Money price, int quantity)
    {
        Product = product;
        Price = price;
        Quantity = quantity;
    }

    public ProductId Product { get; }
    public Money Price { get; }
    public int Quantity { get; private set; }
    public Money Sum => Price.Times(Quantity);

    internal void Increase(int quantity) => Quantity += quantity;
}
