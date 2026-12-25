namespace GymBooking.Screens.Lab.Step6;

/// <summary>
/// Модель правил маршруту Shell: «//» замінює стек, «..» знімає верхню сторінку, решта кладе нову.
/// Справжній Shell робить більше; цих трьох правил досить, щоб передбачити кнопку «Назад».
/// </summary>
public sealed class RouteStack
{
    private readonly List<string> _pages = [];

    public IReadOnlyList<string> Pages => _pages;

    public void GoTo(string route)
    {
        if (route.StartsWith("//", StringComparison.Ordinal))
        {
            _pages.Clear();
            _pages.Add(route.Split('/')[^1]);
            return;
        }

        foreach (var segment in route.Split('/'))
        {
            if (segment == "..")
            {
                _pages.RemoveAt(_pages.Count - 1);
            }
            else
            {
                _pages.Add(segment);
            }
        }
    }
}

public class RouteStackTests
{
    [Fact]
    public void Plain_route_leaves_the_filled_form_under_the_card()
    {
        var shell = new RouteStack();
        shell.GoTo("//main/members");
        shell.GoTo("new-member");
        shell.GoTo("member");

        shell.Pages.ShouldBe(["members", "new-member", "member"]);
    }

    [Fact]
    public void Dots_replace_the_form_with_the_card()
    {
        var shell = new RouteStack();
        shell.GoTo("//main/members");
        shell.GoTo("new-member");
        shell.GoTo("../member");

        shell.Pages.ShouldBe(["members", "member"]);
    }

    [Fact]
    public void Absolute_route_forgets_the_startup_page()
    {
        var shell = new RouteStack();
        shell.GoTo("startup");
        shell.GoTo("//main/schedule");

        shell.Pages.ShouldBe(["schedule"]);
    }
}
