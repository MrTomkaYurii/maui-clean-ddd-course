namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Фаза заняття. Зберігається лише факт скасування; «розпочато» і «завершено»
/// обчислюються з часу, тому вони ніколи не розходяться з годинником.
/// </summary>
public enum SessionPhase
{
    Scheduled,
    InProgress,
    Completed,
    Cancelled,
}
