using Microsoft.Extensions.Time.Testing;
using Todo.Core;

namespace Todo.Tests;

public class NewTodoTests
{
    private readonly FakeStore _store = new();
    private readonly FakeNavigator _navigator = new();

    [Fact]
    public async Task Empty_form_explains_itself_and_stays_open()
    {
        var form = Form();

        await form.SaveCommand.ExecuteAsync(null);

        form.TitleError.ShouldBe("Напишіть, що треба зробити.");
        _navigator.Visited.ShouldBeEmpty();
    }

    [Fact]
    public async Task Error_disappears_as_soon_as_the_person_types()
    {
        var form = Form();
        await form.SaveCommand.ExecuteAsync(null);

        form.Title = "К";

        form.TitleError.ShouldBeNull();
    }

    [Fact]
    public async Task Valid_form_saves_and_goes_back()
    {
        var form = Form();
        form.Title = "Купити каву";

        await form.SaveCommand.ExecuteAsync(null);

        var saved = await _store.LoadAsync(TestContext.Current.CancellationToken);
        saved.ShouldHaveSingleItem().Title.ShouldBe("Купити каву");
        _navigator.Visited.ShouldBe([".."]);
    }

    private NewTodoViewModel Form() => new(_store, _navigator, new FakeTimeProvider());
}
