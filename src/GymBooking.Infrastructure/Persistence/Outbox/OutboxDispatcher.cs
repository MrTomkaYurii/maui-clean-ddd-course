using GymBooking.Application.Abstractions.Events;
using GymBooking.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Persistence.Outbox;

/// <summary>
/// Передає події з outbox обробникам і записує результат доставки. Ним користуються
/// і одиниця роботи (одразу після фіксації), і <see cref="OutboxProcessor"/> (під час запуску).
/// </summary>
/// <remarks>
/// Три можливі результати для кожної події:
/// успіх — рядок позначається обробленим;
/// бізнес-помилка обробника (<see cref="Result"/>) — рядок теж обробленим, а помилка записується
/// в колонку Error і в журнал: повтор нічого не змінить, рішення ухвалює людина (лекція 3, розділ 3.16);
/// виняток — рядок лишається необробленим, лічильник спроб зростає, і подію повторять пізніше.
/// Позначки пишуться окремим UPDATE (<c>ExecuteUpdateAsync</c>), повз трекер змін: інакше
/// разом з ними могли б зберегтися половинчасті зміни обробника, який упав.
/// </remarks>
internal sealed class OutboxDispatcher(
    GymBookingDbContext db,
    IDomainEventPublisher publisher,
    TimeProvider time,
    ILogger<OutboxDispatcher> logger)
{
    public async Task DispatchAsync(
        IReadOnlyList<(Guid MessageId, IDomainEvent Event)> batch, CancellationToken cancellationToken)
    {
        foreach (var (messageId, domainEvent) in batch)
        {
            try
            {
                var errors = await publisher.PublishAsync([domainEvent], cancellationToken);
                string? errorText = null;
                if (errors.Count > 0)
                {
                    errorText = Truncate(string.Join("; ", errors.Select(e => $"{e.Code}: {e.Message}")));
                    logger.HandlerReturnedError(domainEvent.GetType().Name, errorText);
                }

                var now = time.GetUtcNow();
                await db.OutboxMessages
                    .Where(m => m.Id == messageId)
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(m => m.ProcessedAt, now)
                            .SetProperty(m => m.Attempts, m => m.Attempts + 1)
                            .SetProperty(m => m.Error, errorText),
                        cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.HandlerThrew(ex, domainEvent.GetType().Name);

                // Об'єкти в трекері могли лишитися в половинчастому стані. Сценарій, що зберіг подію,
                // свою транзакцію вже зафіксував, тож безпечніше забути все, ніж випадково зберегти зайве.
                db.ChangeTracker.Clear();

                var errorText = Truncate($"{ex.GetType().Name}: {ex.Message}");
                await db.OutboxMessages
                    .Where(m => m.Id == messageId)
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(m => m.Attempts, m => m.Attempts + 1)
                            .SetProperty(m => m.Error, errorText),
                        cancellationToken);
            }
        }
    }

    private static string Truncate(string text) =>
        text.Length <= OutboxMessage.ErrorMaxLength ? text : text[..OutboxMessage.ErrorMaxLength];
}
