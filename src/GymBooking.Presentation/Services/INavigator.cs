namespace GymBooking.Presentation.Services;

/// <summary>Навігація між екранами за маршрутами <see cref="Routes"/>.</summary>
public interface INavigator
{
    Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null);

    Task GoBackAsync();
}

/// <summary>
/// ViewModel, що приймає параметри навігації. Сторінка MAUI передає їй словник
/// з <c>IQueryAttributable</c>, тож сама ViewModel про MAUI нічого не знає.
/// </summary>
public interface INavigationTarget
{
    void ApplyParameters(IReadOnlyDictionary<string, object> parameters);
}

/// <summary>Маршрути застосунку. Абсолютний маршрут (з «//») замінює весь стек сторінок.</summary>
public static class Routes
{
    public const string SignIn = "//sign-in";
    public const string Schedule = "//main/schedule";
    public const string Members = "//main/members";
    public const string Studio = "//main/studio";
    public const string SessionDetails = "session";
    public const string NewSession = "new-session";
    public const string MemberPicker = "member-picker";
    public const string MemberDetails = "member";
    public const string RegisterMember = "new-member";
    public const string PurchaseMembership = "new-membership";
    public const string FreezeMembership = "freeze-membership";
    public const string NewTrainer = "new-trainer";
    public const string NewHall = "new-hall";

    public const string SessionIdParameter = "sessionId";
    public const string MemberIdParameter = "memberId";
    public const string MembershipIdParameter = "membershipId";
    public const string ReasonParameter = "reason";
}
