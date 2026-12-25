namespace Shop.Sales;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Amount = amount;
        Currency = currency;
    }

    public static Money Uah(decimal amount) => new(amount, "UAH");

    public Money Add(Money other) => other.Currency == Currency
        ? new Money(Amount + other.Amount, Currency)
        : throw new InvalidOperationException($"Не можна додати {other.Currency} до {Currency}");

    public Money Times(int count) => new(Amount * count, Currency);
}
