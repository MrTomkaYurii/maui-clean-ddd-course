using Shop.Sales;

namespace Shop.Warehouse;

public sealed class WarehouseTranslator(IWmsClient wms) : IStock
{
    private const string Active = "A";

    public bool IsAvailable(ProductId product, int quantity)
    {
        var item = wms.GetItem(product.Value.ToString("N"));
        return item is { StatusCd: Active } && item.QtyTotal - item.QtyReserved >= quantity;
    }
}
