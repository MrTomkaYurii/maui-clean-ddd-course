using Shop.Domain;

namespace Shop.Application;

/// <summary>Команда: намір покупця, записаний даними.</summary>
public sealed record PlaceOrder(string Customer, string CardToken, IReadOnlyList<OrderLine> Lines);

public sealed class PlaceOrderHandler(IOrders orders, IPayments payments, IUnitOfWork unitOfWork)
{
    public static readonly Refusal PaymentRefused =
        new("PaymentRefused", "Банк не прийняв оплату.");

    public async Task<Outcome<Guid>> HandleAsync(PlaceOrder command, CancellationToken ct = default)
    {
        // 1. Створити агрегат: правила перевіряє він.
        var created = Order.Create(command.Customer, command.Lines);
        if (!created.IsOk) return created.Refusal!;
        var order = created.Value!;

        // 2. Попросити зовнішній світ через порт.
        var paymentId = await payments.ChargeAsync(order.Id, order.Total, command.CardToken, ct);
        if (paymentId is null) return PaymentRefused;

        // 3. Змінити агрегат і зберегти один раз.
        order.MarkPaid(paymentId);
        orders.Add(order);
        await unitOfWork.SaveAsync(ct);
        return order.Id;
    }
}
