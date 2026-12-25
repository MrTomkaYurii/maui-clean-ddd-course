namespace GymBooking.Screens.Lab.Step3;

public class PageStateTests
{
    [Fact]
    public void Three_flags_drift_into_an_impossible_picture()
    {
        var page = new ThreeFlags();
        page.Start();
        page.Failed();

        page.Start();                          // людина натиснула «Спробувати ще раз»
        (page.IsLoading && page.HasError).ShouldBeTrue();

        page.Loaded(count: 0);
        (page.IsEmpty && page.HasError).ShouldBeTrue();
    }

    [Fact]
    public void One_state_cannot_contradict_itself()
    {
        var page = new OneState();
        page.Start();
        page.Failed();
        page.Start();
        page.Loaded(count: 0);

        page.State.ShouldBe(PageState.Empty);
        page.Shows().ShouldBe("пояснення і кнопка дії");
    }

    [Fact]
    public void Every_state_has_its_own_picture()
    {
        var page = new OneState();
        var pictures = new List<string> { page.Shows() };
        page.Loaded(3);
        pictures.Add(page.Shows());
        page.Loaded(0);
        pictures.Add(page.Shows());
        page.Failed();
        pictures.Add(page.Shows());

        pictures.Distinct().Count().ShouldBe(Enum.GetValues<PageState>().Length);
    }
}
