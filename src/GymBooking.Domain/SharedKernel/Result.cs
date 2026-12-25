namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Результат операції, яка може законно не вдатися через бізнес-правило.
/// Порушення правила — очікуваний сценарій (адміністратор спробував записати клієнта двічі),
/// тому він повертається як значення, а не кидається як виняток. Винятки лишаються для
/// помилок програміста і збоїв інфраструктури.
/// </summary>
public class Result : IFailable<Result>
{
    protected Result(bool isSuccess, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (isSuccess == (error != Error.None))
        {
            throw new ArgumentException("Успішний результат не має помилки, а невдалий — має.", nameof(error));
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error Error { get; }

    public static Result Success() => new(true, Error.None);

    public static Result Failure(Error error) => new(false, error);

    static Result IFailable<Result>.Fail(Error reason) => Failure(reason);

    public static Result<TValue> Success<TValue>(TValue value) => new(value, true, Error.None);

    public static Result<TValue> Failure<TValue>(Error error) => new(default, false, error);

    /// <summary>Дає змогу писати <c>return SchedulingErrors.AlreadyBooked;</c> у методі, що повертає Result.</summary>
    public static implicit operator Result(Error error) => Failure(error);

    public static Result FromError(Error error) => Failure(error);
}

/// <summary>Результат зі значенням: або <see cref="Value"/>, або <see cref="Result.Error"/>.</summary>
public sealed class Result<TValue> : Result, IFailable<Result<TValue>>
{
    private readonly TValue? _value;

    internal Result(TValue? value, bool isSuccess, Error error) : base(isSuccess, error) => _value = value;

    /// <summary>Значення успішного результату. Звертання до значення невдалого результату — помилка програміста.</summary>
    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Результат невдалий ({Error}), значення немає.");

    static Result<TValue> IFailable<Result<TValue>>.Fail(Error reason) => Failure<TValue>(reason);

    public static implicit operator Result<TValue>(TValue value) => Success(value);

    public static implicit operator Result<TValue>(Error error) => Failure<TValue>(error);

#pragma warning disable CA1000 // Іменовані альтернативи операторам (CA2225) мусять бути статичними.
    public static Result<TValue> FromValue(TValue value) => Success(value);

    public static new Result<TValue> FromError(Error error) => Failure<TValue>(error);
#pragma warning restore CA1000
}
