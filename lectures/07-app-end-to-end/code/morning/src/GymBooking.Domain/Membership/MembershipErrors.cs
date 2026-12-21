using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>Каталог помилок контексту Абонементи; коди збігаються з номерами правил.</summary>
public static class MembershipErrors
{
    public static readonly Error NameInvalid =
        new("Membership.Name", $"Ім'я клієнта має містити від {PersonName.MinLength} до {PersonName.MaxLength} символів.");

    public static readonly Error PhoneInvalid =
        new("Membership.Phone", "Потрібен український мобільний номер із 10 цифр, наприклад 067 123 45 67.");

    public static readonly Error PeriodInvalid =
        new("Membership.Period", "Кінець періоду не може бути раніше за його початок.");

    public static readonly Error PlanNameRequired =
        new("Membership.PlanName", "Назва плану абонемента обов'язкова.");

    public static readonly Error PlanVisitsOutOfRange =
        new("Membership.PlanVisits", $"Кількість візитів має бути від 1 до {MembershipPlan.MaxVisits}.");

    public static readonly Error PlanDurationOutOfRange =
        new("Membership.PlanDuration", $"Тривалість абонемента має бути від 1 до {MembershipPlan.MaxDurationDays} днів.");

    public static readonly Error PlanTimeInvalid =
        new("Membership.PlanTime", "Межа часу плану має бути пізніше за початок доби.");

    public static readonly Error OutsidePlanHours =
        new("BR-15", "Абонемент не діє на заняття, що починається о цій годині.");

    public static readonly Error NotValidOnDate = new("BR-07", "Абонемент не чинний на цю дату.");

    public static readonly Error FrozenOnDate = new("BR-07", "Абонемент заморожено на цю дату.");

    public static readonly Error VisitsExhausted = new("I2", "Візити за абонементом вичерпано.");

    public static readonly Error AlreadyFrozen =
        new("BR-09", "Абонемент можна заморозити лише один раз за строк дії.");

    public static readonly Error FreezeTooLong =
        new("BR-09", $"Заморозка триває не довше {Membership.MaxFreezeDays} днів.");

    public static readonly Error FreezeExpired = new("BR-09", "Прострочений абонемент заморозити не можна.");

    public static readonly Error FreezeExhausted = new("BR-09", "Вичерпаний абонемент заморозити не можна.");

    public static readonly Error FreezeStartInvalid =
        new("BR-09", "Заморозка має починатися не раніше сьогодні і в межах строку дії абонемента.");
}
