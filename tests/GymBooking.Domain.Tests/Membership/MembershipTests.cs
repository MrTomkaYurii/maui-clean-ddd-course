using GymBooking.Domain.Membership;
using GymBooking.Domain.Membership.Events;

// Тип Membership має ту саму назву, що й простір імен контексту. У просторі імен
// GymBooking.Domain.Tests.Membership компілятор знайшов би спершу простір імен
// GymBooking.Domain.Membership (CS0118), тому даємо типу псевдонім.
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Domain.Tests.Membership;

/// <summary>Абонемент: інваріанти I1–I5, правила BR-07–BR-09.</summary>
public sealed class MembershipTests
{
    private static readonly DateOnly Feb1 = new(2027, 2, 1);
    private static readonly MembershipPlan EightVisits = MembershipPlan.Limited("8 занять", 8, 30).Value;
    private static readonly MembershipPlan Unlimited = MembershipPlan.Unlimited("Безліміт", 30).Value;

    private static MembershipAggregate Purchase(MembershipPlan plan)
    {
        var membership = MembershipAggregate.Purchase(MemberId.New(), plan, Feb1);
        membership.ClearDomainEvents();
        return membership;
    }

    [Fact]
    public void Purchase_sets_validity_and_visits()
    {
        var membership = MembershipAggregate.Purchase(MemberId.New(), EightVisits, Feb1);

        membership.Validity.ShouldBe(DateRange.Create(Feb1, new DateOnly(2027, 3, 2)).Value);
        membership.RemainingVisits.ShouldBe(8);
        membership.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<MembershipPurchased>();
    }

    [Fact]
    public void Consumed_bookings_cannot_be_changed_from_outside()
    {
        var membership = Purchase(EightVisits);
        membership.ConsumeVisit(Guid.NewGuid(), Feb1.AddDays(3)).ShouldSucceed();

        // Колекцію можна лише читати: обгортка не приводиться до HashSet, а її ISet-методи кидають виняток.
        membership.ConsumedBookings.ShouldNotBeOfType<HashSet<Guid>>();
        Should.Throw<NotSupportedException>(() => ((ISet<Guid>)membership.ConsumedBookings).Add(Guid.NewGuid()));
        membership.ConsumedBookings.Count.ShouldBe(1);
    }

    [Fact]
    public void Consuming_visit_decrements_remaining()
    {
        var membership = Purchase(EightVisits);

        membership.ConsumeVisit(Guid.NewGuid(), Feb1.AddDays(3)).Value.ShouldBeTrue();

        membership.RemainingVisits.ShouldBe(7);
        membership.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<VisitConsumed>().RemainingVisits.ShouldBe(7);
    }

    [Fact]
    public void Same_booking_is_consumed_only_once()   // I3, BR-08
    {
        var membership = Purchase(EightVisits);
        var booking = Guid.NewGuid();
        membership.ConsumeVisit(booking, Feb1);

        var second = membership.ConsumeVisit(booking, Feb1);

        second.Value.ShouldBeFalse();
        membership.RemainingVisits.ShouldBe(7);
        membership.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void Last_visit_raises_VisitsExhausted_and_next_is_rejected()   // I2
    {
        var membership = Purchase(MembershipPlan.Limited("Разове", 1, 7).Value);

        membership.ConsumeVisit(Guid.NewGuid(), Feb1);

        membership.IsExhausted.ShouldBeTrue();
        membership.DomainEvents.OfType<VisitsExhausted>().ShouldHaveSingleItem();
        membership.ConsumeVisit(Guid.NewGuid(), Feb1).ShouldFailWith("I2");
    }

    [Fact]
    public void Unlimited_membership_has_no_remaining_count()
    {
        var membership = Purchase(Unlimited);

        membership.ConsumeVisit(Guid.NewGuid(), Feb1);

        membership.RemainingVisits.ShouldBeNull();
        membership.IsExhausted.ShouldBeFalse();
    }

    [Fact]
    public void Visit_outside_validity_is_rejected()   // I1, BR-07
    {
        var membership = Purchase(EightVisits);

        membership.ConsumeVisit(Guid.NewGuid(), Feb1.AddDays(30)).ShouldFailWith("BR-07");
    }

    [Fact]
    public void Freeze_extends_validity_by_its_length()   // I5, BR-09
    {
        var membership = Purchase(EightVisits);
        var period = DateRange.StartingOn(Feb1.AddDays(10), 7).Value;

        membership.Freeze(period, today: Feb1);

        membership.Validity.End.ShouldBe(new DateOnly(2027, 3, 9));
        membership.IsFrozenOn(Feb1.AddDays(12)).ShouldBeTrue();
        membership.CanAttendOn(Feb1.AddDays(12)).ShouldBeFalse();
        membership.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<MembershipFrozen>()
            .NewValidTo.ShouldBe(new DateOnly(2027, 3, 9));
    }

    [Fact]
    public void Membership_can_be_frozen_only_once()   // I4
    {
        var membership = Purchase(EightVisits);
        membership.Freeze(DateRange.StartingOn(Feb1.AddDays(2), 3).Value, Feb1);

        membership.Freeze(DateRange.StartingOn(Feb1.AddDays(20), 3).Value, Feb1).ShouldFailWith("BR-09");
    }

    [Fact]
    public void Freeze_longer_than_fourteen_days_is_rejected()   // I4
    {
        var membership = Purchase(EightVisits);

        membership.Freeze(DateRange.StartingOn(Feb1, 15).Value, Feb1).ShouldFail();
    }

    [Fact]
    public void Visit_during_freeze_is_rejected()
    {
        var membership = Purchase(EightVisits);
        membership.Freeze(DateRange.StartingOn(Feb1.AddDays(2), 3).Value, Feb1);

        membership.ConsumeVisit(Guid.NewGuid(), Feb1.AddDays(3)).ShouldFail();
    }

    [Fact]
    public void Expire_marks_overdue_membership_once()   // P7
    {
        var membership = Purchase(EightVisits);

        membership.Expire(new DateOnly(2027, 3, 2)).ShouldBeFalse();
        membership.Expire(new DateOnly(2027, 3, 3)).ShouldBeTrue();
        membership.Expire(new DateOnly(2027, 3, 4)).ShouldBeFalse();

        membership.IsExpired.ShouldBeTrue();
        membership.DomainEvents.OfType<MembershipExpired>().ShouldHaveSingleItem();
    }
}
