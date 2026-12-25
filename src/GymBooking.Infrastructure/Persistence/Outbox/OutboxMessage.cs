namespace GymBooking.Infrastructure.Persistence.Outbox;

/// <summary>
/// Рядок outbox: доменна подія, збережена в тій самій транзакції, що й зміни агрегата.
/// Поки <see cref="ProcessedAt"/> порожнє, подія вважається недоставленою, і під час наступного
/// запуску <see cref="OutboxProcessor"/> передасть її обробникам ще раз (лекція 3, розділ 3.16).
/// </summary>
/// <remarks>
/// Тут живуть технічні метадані доставки, про які домен не знає (лекція 1, розділ 1.20):
/// ідентифікатор повідомлення, момент запису, кількість спроб і текст останньої помилки.
/// </remarks>
public sealed class OutboxMessage
{
    public const int TypeMaxLength = 100;

    public const int ErrorMaxLength = 1000;

    /// <summary>Після стількох невдалих спроб подію більше не повторюють; її бачить власник у звіті (лекція 7, розділ 7.8).</summary>
    public const int MaxAttempts = 5;

    private OutboxMessage(Guid id, string type, string payload, DateTimeOffset occurredAt)
    {
        Id = id;
        Type = type;
        Payload = payload;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private set; }

    /// <summary>Коротка назва типу події, наприклад «AttendanceMarked».</summary>
    public string Type { get; private set; }

    /// <summary>Подія у форматі JSON.</summary>
    public string Payload { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Коли всі обробники відпрацювали (успішно чи з бізнес-помилкою).</summary>
    public DateTimeOffset? ProcessedAt { get; private set; }

    public int Attempts { get; private set; }

    /// <summary>Бізнес-помилки обробників або текст винятку останньої спроби.</summary>
    public string? Error { get; private set; }

    internal static OutboxMessage Create(string type, string payload, DateTimeOffset occurredAt) =>
        new(Guid.CreateVersion7(), type, payload, occurredAt);
}
