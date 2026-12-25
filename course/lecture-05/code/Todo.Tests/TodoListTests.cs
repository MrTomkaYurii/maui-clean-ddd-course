using Todo.Core;

namespace Todo.Tests;

public class TodoListTests
{
    private readonly FakeStore _store =
        new(new TodoItem(1, "Купити хліб"), new TodoItem(2, "Здати лабораторну"));

    private readonly FakeNavigator _navigator = new();

    [Fact]
    public async Task Loaded_items_are_shown()
    {
        var screen = Screen();

        await screen.LoadCommand.ExecuteAsync(null);

        screen.State.ShouldBe(PageState.Content);
        screen.Items.Select(i => i.Title).ShouldBe(["Купити хліб", "Здати лабораторну"]);
        screen.LeftText.ShouldBe("Лишилося: 2");
    }

    [Fact]
    public async Task Ticking_an_item_updates_the_total()
    {
        var screen = Screen();
        await screen.LoadCommand.ExecuteAsync(null);
        var heard = new List<string?>();
        screen.PropertyChanged += (_, e) => heard.Add(e.PropertyName);

        screen.Items[0].Done = true;

        heard.ShouldContain(nameof(screen.LeftText));
        screen.LeftText.ShouldBe("Лишилося: 1");
    }

    [Fact]
    public async Task Broken_store_becomes_an_error_with_words()
    {
        _store.Broken = true;
        var screen = Screen();

        await screen.LoadCommand.ExecuteAsync(null);

        screen.State.ShouldBe(PageState.Error);
        screen.ErrorMessage.ShouldBe("Не вдалося прочитати справи. Спробуйте ще раз.");
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Полити квіти", true)]
    public void Empty_title_cannot_be_added(string title, bool allowed)
    {
        var screen = Screen();
        screen.NewTitle = title;

        screen.AddCommand.CanExecute(null).ShouldBe(allowed);
    }

    [Fact]
    public async Task New_item_appears_and_the_field_is_cleared()
    {
        var screen = Screen();
        await screen.LoadCommand.ExecuteAsync(null);
        screen.NewTitle = "  Полити квіти ";

        await screen.AddCommand.ExecuteAsync(null);

        screen.Items[^1].Title.ShouldBe("Полити квіти");
        screen.NewTitle.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task Item_is_removed_only_after_a_yes(bool answer, int left)
    {
        var screen = Screen(answer);
        await screen.LoadCommand.ExecuteAsync(null);

        await screen.RemoveCommand.ExecuteAsync(screen.Items[0]);

        screen.Items.Count.ShouldBe(left);
    }

    [Fact]
    public async Task Tap_opens_the_details_of_that_item()
    {
        var screen = Screen();
        await screen.LoadCommand.ExecuteAsync(null);

        await screen.OpenCommand.ExecuteAsync(screen.Items[1]);

        _navigator.Visited.ShouldBe(["todo?id=2"]);
    }

    private TodoListViewModel Screen(bool answer = true) =>
        new(_store, _navigator, new FakeDialogs(answer));
}
