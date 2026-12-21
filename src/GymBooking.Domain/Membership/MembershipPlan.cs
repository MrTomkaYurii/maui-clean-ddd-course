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

    public static MembershipPlan Limited(string name, int visits, int durationDays) =>
        visits is < 1 or > MaxVisits
            ? throw new DomainException($"Кількість візитів має бути від 1 до {MaxVisits}.")
            : Create(name, visits, durationDays);

    public static MembershipPlan Unlimited(string name, int durationDays) => Create(name, null, durationDays);

    private static MembershipPlan Create(string name, int? visits, int durationDays)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Назва плану абонемента обов'язкова.");
        }

        return durationDays is < 1 or > MaxDurationDays
            ? throw new DomainException($"Тривалість абонемента має бути від 1 до {MaxDurationDays} днів.")
            : new MembershipPlan(name.Trim(), visits, durationDays);
    }
}
