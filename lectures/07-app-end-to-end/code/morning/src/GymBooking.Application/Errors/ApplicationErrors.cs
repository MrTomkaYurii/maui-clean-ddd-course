using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Errors;

/// <summary>
/// Помилки шару застосунку. Агрегат не може повідомити, що його не існує,
/// і не бачить інших агрегатів, тому ці правила перевіряють сценарії.
/// Коди BR-xx посилаються на каталог бізнес-правил (docs/design/08-use-cases.md).
/// </summary>
public static class ApplicationErrors
{
    public static readonly Error SessionNotFound = new("Scheduling.SessionNotFound", "Заняття не знайдено.");

    public static readonly Error TrainerNotFound = new("Scheduling.TrainerNotFound", "Тренера не знайдено.");

    public static readonly Error HallNotFound = new("Scheduling.HallNotFound", "Зал не знайдено.");

    public static readonly Error HallNameTaken = new("Scheduling.HallNameTaken", "Зал з такою назвою вже є.");

    public static readonly Error MemberNotFound = new("Membership.MemberNotFound", "Клієнта не знайдено.");

    public static readonly Error MembershipNotFound = new("Membership.MembershipNotFound", "Абонемент не знайдено.");

    public static readonly Error PhoneAlreadyRegistered =
        new("BR-13", "Клієнт з таким телефоном уже зареєстрований.");

    public static readonly Error MembershipsOverlap =
        new("BR-10", "Новий абонемент перетинається в часі з чинним абонементом клієнта.");

    public static readonly Error NoValidMembership =
        new("BR-07", "У клієнта немає чинного абонемента на дату заняття.");

    public static readonly Error MembershipFrozenOnDate =
        new("BR-07", "Абонемент клієнта заморожено на дату заняття.");

    public static readonly Error VisitsExhausted =
        new("BR-07", "Візити за абонементом клієнта вичерпано.");

    public static readonly Error OutsidePlanHours =
        new("BR-15", "Абонемент клієнта не діє на заняття, що починається о цій годині.");

    public static readonly Error NoMembershipForVisit =
        new("P2", "Не знайдено абонемента, з якого можна списати візит.");
}
