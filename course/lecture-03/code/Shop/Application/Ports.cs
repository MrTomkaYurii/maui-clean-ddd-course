namespace Shop.Application;

/// <summary>Порт: чого сценарієві треба від банку, його словами.</summary>
public interface IPayments
{
    /// <returns>Номер платежу або null, якщо банк відмовив.</returns>
    Task<string?> ChargeAsync(Guid orderId, decimal amount, string cardToken,
        CancellationToken ct = default);
}

/// <summary>Одиниця роботи: зберегти все, що змінилося, разом.</summary>
public interface IUnitOfWork
{
    Task SaveAsync(CancellationToken ct = default);
}
