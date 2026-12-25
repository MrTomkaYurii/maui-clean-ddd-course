using Shop.Common;

namespace Shop.Sales;

public static class OrderErrors
{
    public static readonly Error Empty =
        new("Order.Empty", "У замовленні немає товарів");
    public static readonly Error NotDraft =
        new("Order.NotDraft", "Замовлення вже оформлено, змінити його не можна");
    public static readonly Error BadQuantity =
        new("Order.BadQuantity", "Кількість має бути більшою за нуль");
    public static readonly Error OverLimit =
        new("Order.OverLimit", "Сума перевищує 20 000 грн");
    public static readonly Error AlreadyShipped =
        new("Order.AlreadyShipped", "Посилка вже в дорозі");
    public static readonly Error NotPlaced =
        new("Order.NotPlaced", "Відправити можна лише оформлене замовлення");
}
