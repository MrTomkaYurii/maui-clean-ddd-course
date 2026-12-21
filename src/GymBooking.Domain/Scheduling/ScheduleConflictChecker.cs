using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Доменний сервіс для правила BR-06 «тренер і зал без накладок».
/// Правило стосується кількох занять одразу, тому не може жити в одному агрегаті:
/// жоден екземпляр ClassSession не бачить інших занять. Сервіс не має стану і не знає
/// про базу даних — сценарій сам завантажує заняття дня і передає їх сюди.
/// </summary>
public static class ScheduleConflictChecker
{
    /// <param name="trainerId">Тренер нового або перенесеного заняття.</param>
    /// <param name="hallId">Зал нового або перенесеного заняття.</param>
    /// <param name="slot">Бажаний слот.</param>
    /// <param name="existingSessions">Заняття, які можуть перетинатися (зазвичай — заняття того самого дня).</param>
    /// <param name="ignoredSessionId">Заняття, яке переносять: воно не конфліктує саме з собою.</param>
    public static void EnsureNoConflicts(
        TrainerId trainerId,
        HallId hallId,
        TimeSlot slot,
        IEnumerable<ClassSession> existingSessions,
        ClassSessionId? ignoredSessionId = null)
    {
        ArgumentNullException.ThrowIfNull(slot);
        ArgumentNullException.ThrowIfNull(existingSessions);

        var overlapping = existingSessions.Where(s =>
            !s.IsCancelled && s.Id != ignoredSessionId && s.Slot.Overlaps(slot));

        foreach (var session in overlapping)
        {
            if (session.TrainerId == trainerId)
            {
                throw new DomainException(
                    $"Тренер уже веде заняття «{session.Title}» о {session.Slot.Start:HH:mm}.", "BR-06");
            }

            if (session.HallId == hallId)
            {
                throw new DomainException(
                    $"Зал зайнятий заняттям «{session.Title}» о {session.Slot.Start:HH:mm}.", "BR-06");
            }
        }
    }
}
