namespace Shop.Warehouse;

/// Чужа програма складу: назви полів вибирали не ми.
public sealed record WmsItem(int QtyTotal, int QtyReserved, string StatusCd);

public interface IWmsClient
{
    WmsItem? GetItem(string code);
}
