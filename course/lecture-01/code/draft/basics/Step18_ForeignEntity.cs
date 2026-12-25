namespace Basics.Step18;

public class Membership
{
    public DateOnly ValidTo { get; set; }
    public int? VisitsLeft { get; set; }
    public bool IsFrozen { get; set; }
}

// Розклад отримав чужу сутність цілком і сам вирішує, що означають її поля.
public class BookingDesk
{
    public bool CanBook(Membership membership, DateOnly date) =>
        membership.ValidTo >= date && membership.VisitsLeft > 0;
}
