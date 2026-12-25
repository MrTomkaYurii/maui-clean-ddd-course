using GymBooking.Application.Abstractions.Persistence;

namespace GymBooking.Workshop.Step42_Ports;

/// <summary>Одиниця роботи в пам'яті: фіксувати нічого, тож лише рахуємо виклики.</summary>
public sealed class CountingUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SaveCount++;
        return Task.CompletedTask;
    }
}
