using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Каталог помилок контексту Розклад. Помилки — частина єдиної мови: адміністратор бачить
/// саме ці повідомлення, а коди збігаються з номерами правил у docs/design/08-use-cases.md.
/// </summary>
public static class SchedulingErrors
{
    public static readonly Error CapacityOutOfRange =
        new("BR-14", $"Місткість має бути від {Capacity.Min} до {Capacity.Max}.");

    public static readonly Error CapacityExceedsHall =
        new("BR-14", "Місткість заняття не може бути більшою за місткість залу.");

    public static readonly Error CapacityBelowBooked =
        new("I6", "Не можна зменшити місткість нижче кількості записаних.");

    public static readonly Error DurationOutOfRange =
        new("Scheduling.Duration", "Тривалість заняття має бути від 15 хвилин до 4 годин.");

    public static readonly Error TitleRequired = new("Scheduling.Title", "Назва заняття обов'язкова.");

    public static readonly Error TitleTooLong =
        new("Scheduling.Title", $"Назва заняття не може бути довшою за {SessionTitle.MaxLength} символів.");

    public static readonly Error TrainerNameInvalid =
        new("Scheduling.TrainerName", $"Ім'я тренера обов'язкове і не довше за {TrainerName.MaxLength} символів.");

    public static readonly Error HallNameInvalid =
        new("Scheduling.HallName", $"Назва залу обов'язкова і не довша за {HallName.MaxLength} символів.");

    public static readonly Error TrainerInactive =
        new("Scheduling.TrainerInactive", "Неактивному тренеру не можна призначати заняття.");

    public static readonly Error StartInPast =
        new("Scheduling.StartInPast", "Заняття можна запланувати або перенести лише на майбутній час.");

    public static readonly Error WrongHall =
        new("Scheduling.WrongHall", "Передано не той зал, у якому проходить заняття.");

    public static readonly Error BookingClosed =
        new("BR-03", "Записатися можна лише на заплановане заняття до його початку.");

    public static readonly Error AlreadyBooked =
        new("BR-02", "Клієнт уже записаний на це заняття або стоїть у листі очікування.");

    public static readonly Error CancellationClosed =
        new("BR-04", "Скасувати запис можна лише до початку заняття.");

    public static readonly Error NoActiveBooking =
        new("Scheduling.NoActiveBooking", "Клієнт не має активного запису на це заняття.");

    public static readonly Error NotOnWaitlist =
        new("Scheduling.NotOnWaitlist", "Клієнта немає в листі очікування цього заняття.");

    public static readonly Error OutsideMarkingWindow =
        new("BR-12", "Відмітку можна зробити від початку заняття до 24 годин після завершення.");

    public static readonly Error SessionNotChangeable =
        new("BR-11", "Змінити або скасувати можна лише заплановане заняття до його початку.");

    public static readonly Error ReasonRequired =
        new("BR-11", "Вкажіть причину скасування заняття.");

    public static readonly Error TrainerBusy =
        new("BR-06", "Тренер у цей час уже веде інше заняття.");

    public static readonly Error HallBusy =
        new("BR-06", "Зал у цей час зайнятий іншим заняттям.");
}
