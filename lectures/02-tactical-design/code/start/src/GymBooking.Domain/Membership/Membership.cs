using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>Абонемент: право відвідувати заняття протягом строку дії.</summary>
public class Membership
{
    public MemberId MemberId { get; set; }
    public DateOnly ValidTo { get; set; }

    /// <summary>Скільки візитів лишилося; null означає безлімітний абонемент.</summary>
    public int? VisitsLeft { get; set; }

    /// <summary>BR-07: абонемент чинний на дату і візити не вичерпано.</summary>
    public bool Covers(DateOnly date) => date <= ValidTo && VisitsLeft is null or > 0;
}
