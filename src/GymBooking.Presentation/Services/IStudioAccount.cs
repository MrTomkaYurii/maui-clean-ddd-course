using GymBooking.Domain.SharedKernel;

namespace GymBooking.Presentation.Services;

/// <summary>Хто працює за цим пристроєм (лекція 6, розділ 6.11). Екранам не важливо, де зберігається токен.</summary>
public interface IStudioAccount
{
    /// <summary>Сервер є, а чинного входу немає.</summary>
    bool NeedsSignIn { get; }

    /// <summary>Ім'я працівника або <c>null</c>, якщо застосунок працює без сервера.</summary>
    string? DisplayName { get; }

    Task<Result> SignInAsync(string login, string password, CancellationToken cancellationToken = default);

    Task SignOutAsync();
}

/// <summary>Застосунок без сервера: база на пристрої, входити нікуди.</summary>
public sealed class LocalAccount : IStudioAccount
{
    public bool NeedsSignIn => false;

    public string? DisplayName => null;

    public Task<Result> SignInAsync(string login, string password, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success());

    public Task SignOutAsync() => Task.CompletedTask;
}

/// <summary>Вхід скінчився посеред роботи. Хто саме це почує, відправник не знає.</summary>
public sealed record SignedOutMessage(string Reason);
