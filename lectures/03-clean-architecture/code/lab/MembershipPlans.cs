namespace GymBooking.Lab;

/// <summary>Візит, на який претендує клієнт.</summary>
public record Visit(DateOnly Day, TimeOnly StartsAt);

/// <summary>Вид абонемента. Спільне правило тут, особливе в нащадків.</summary>
public abstract record MembershipPlan(DateOnly ValidTo)
{
    public bool Allows(Visit visit) => visit.Day <= ValidTo && AllowsWithinPeriod(visit);

    protected abstract bool AllowsWithinPeriod(Visit visit);
}

public record UnlimitedPlan(DateOnly ValidTo) : MembershipPlan(ValidTo)
{
    protected override bool AllowsWithinPeriod(Visit visit) => true;
}

public record VisitPackPlan(DateOnly ValidTo, int VisitsLeft) : MembershipPlan(ValidTo)
{
    protected override bool AllowsWithinPeriod(Visit visit) => VisitsLeft > 0;
}

/// <summary>З'явився пізніше. Жоден із класів вище не змінився.</summary>
public record MorningPlan(DateOnly ValidTo) : MembershipPlan(ValidTo)
{
    protected override bool AllowsWithinPeriod(Visit visit) => visit.StartsAt < new TimeOnly(12, 0);
}
