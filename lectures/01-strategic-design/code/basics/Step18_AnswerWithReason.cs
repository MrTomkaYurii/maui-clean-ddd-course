namespace Basics.Step18.Answer;

// Мова Розкладу: що побачить адміністраторка, коли записати не можна.
public enum AttendanceEligibility
{
    Allowed,
    NoValidMembership,
    MembershipFrozen,
    VisitsExhausted,
}

public interface IMembershipGateway
{
    AttendanceEligibility Check(int memberId, DateOnly sessionDate);
}

// Мова Абонементів: як влаштовано картку клієнта.
public record MembershipCard(DateOnly ValidTo, int? VisitsLeft, DateOnly? FrozenUntil);

public class MembershipDesk(Dictionary<int, MembershipCard> cards)
{
    public MembershipCard? FindCard(int memberId) => cards.GetValueOrDefault(memberId);
}

// Перекладач: таблиця перекладу, записана виразом switch.
public class MembershipGateway(MembershipDesk desk) : IMembershipGateway
{
    public AttendanceEligibility Check(int memberId, DateOnly sessionDate) =>
        desk.FindCard(memberId) switch
        {
            null => AttendanceEligibility.NoValidMembership,
            var card when card.ValidTo < sessionDate => AttendanceEligibility.NoValidMembership,
            var card when card.FrozenUntil >= sessionDate => AttendanceEligibility.MembershipFrozen,
            { VisitsLeft: 0 } => AttendanceEligibility.VisitsExhausted,
            _ => AttendanceEligibility.Allowed,
        };
}
