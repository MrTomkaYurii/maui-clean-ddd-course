using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>
/// План абонемента: умови, на яких його оформлюють. «8 занять на 30 днів» або
/// «Безліміт на 30 днів». <see cref="Visits"/> = null означає безлімітний план,
/// <see cref="StartsBefore"/> = null — план без обмеження за часом початку заняття (BR-15).
/// </summary>
public sealed record MembershipPlan
{
    public const int MaxVisits = 100;
    public const int MaxDurationDays = 366;

    private MembershipPlan(string name, int? visits, int durationDays, TimeOnly? startsBefore = null)
    {
        Name = name;
        Visits = visits;
        DurationDays = durationDays;
        StartsBefore = startsBefore;
    }

    public string Name { get; }

    public int? Visits { get; }

    public int DurationDays { get; }

    /// <summary>Заняття має початися раніше за цей час (BR-15); null — будь-коли.</summary>
    public TimeOnly? StartsBefore { get; }

    public bool IsUnlimited => Visits is null;

    /// <summary>Чи дозволяє план заняття, яке починається о цій годині. Рівно о межі — вже ні.</summary>
    public bool AllowsStartAt(TimeOnly start) => StartsBefore is not TimeOnly limit || start < limit;

    /// <summary>Той самий план, але лише для занять, що починаються до вказаного часу.</summary>
    public Result<MembershipPlan> OnlyStartingBefore(TimeOnly time) =>
        time == TimeOnly.MinValue
            ? MembershipErrors.PlanTimeInvalid
            : new MembershipPlan(Name, Visits, DurationDays, time);

    public static Result<MembershipPlan> Limited(string? name, int visits, int durationDays) =>
        visits is < 1 or > MaxVisits ? MembershipErrors.PlanVisitsOutOfRange : Create(name, visits, durationDays);

    public static Result<MembershipPlan> Unlimited(string? name, int durationDays) => Create(name, null, durationDays);

    private static Result<MembershipPlan> Create(string? name, int? visits, int durationDays)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return MembershipErrors.PlanNameRequired;
        }

        return durationDays is < 1 or > MaxDurationDays
            ? MembershipErrors.PlanDurationOutOfRange
            : new MembershipPlan(name.Trim(), visits, durationDays);
    }
}
