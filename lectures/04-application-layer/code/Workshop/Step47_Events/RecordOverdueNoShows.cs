using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;

namespace GymBooking.Workshop.Step47_Events;

/// <summary>
/// Політика P8: через 24 години після заняття невідмічені записи стають неявками.
/// Команду надсилає не людина, а плин часу: під час запуску застосунку і раз на годину.
/// Повертає кількість щойно зафіксованих неявок.
/// </summary>
public sealed record RecordOverdueNoShows : ICommand<int>;

public sealed class RecordOverdueNoShowsHandler(
    IClassSessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider time) : ICommandHandler<RecordOverdueNoShows, int>
{
    /// <summary>Планшет міг лежати вимкненим; далі за місяць назад не дивимося.</summary>
    public static readonly TimeSpan LookBack = TimeSpan.FromDays(31);

    public async Task<Result<int>> HandleAsync(
        RecordOverdueNoShows command, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var candidates = await sessions.ListStartingBetweenAsync(
            now - LookBack, now - ClassSession.MarkingWindow, cancellationToken);

        var total = 0;
        foreach (var session in candidates)
        {
            var recorded = session.RecordNoShowsAfterMarkingWindow(now);
            if (recorded == 0)
            {
                continue;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);   // одне заняття, одна транзакція
            total += recorded;
        }

        return total;
    }
}
