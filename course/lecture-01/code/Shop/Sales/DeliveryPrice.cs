namespace Shop.Sales;

public sealed record Parcel(decimal WeightKg, string City);

public static class DeliveryPrice
{
    public static Money For(Order order, Parcel parcel, string warehouseCity)
    {
        if (FreeDelivery.IsSatisfiedBy(order)) return Money.Uah(0);

        var basePrice = parcel.City == warehouseCity ? Money.Uah(50) : Money.Uah(80);
        var extraKilos = Math.Max(0, (int)Math.Ceiling(parcel.WeightKg) - 2);
        return basePrice.Add(Money.Uah(10).Times(extraKilos));
    }
}

public static class FreeDelivery
{
    public static bool IsSatisfiedBy(Order order) => order.Total.Amount >= 1_500;
}
