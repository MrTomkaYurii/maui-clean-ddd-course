using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>
/// План абонемента: умови, на яких його оформлюють. «8 занять на 30 днів» або
/// «Безліміт на 30 днів». <see cref="Visits"/> = null означає безлімітний план.
/// </summary>
public sealed record MembershipPlan
{
    public const int MaxVisits = 100;
    public const int MaxDurationDays = 366;

    private MembershipPlan(string name, int? visits, int durationDays)
    {
        Name = name;
        Visits = visits;
        DurationDays = durationDays;
    }

    public string Name { get; }

    public int? Visits { get; }

    public int DurationDays { get; }

    public bool IsUnlimited => Visits is null;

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
