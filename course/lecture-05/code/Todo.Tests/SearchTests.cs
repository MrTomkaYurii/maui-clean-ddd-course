using Microsoft.Extensions.Time.Testing;
using Todo.Core;

namespace Todo.Tests;

public class SearchTests
{
    private readonly FakeStore _store =
        new(new TodoItem(1, "Купити хліб"), new TodoItem(2, "Купити каву"));

    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public async Task Store_is_asked_once_after_the_pause()
    {
        var search = new SearchViewModel(_store, _clock);

        foreach (var text in new[] { "к", "ка", "кав" })
        {
            search.Text = text;
            _clock.Advance(TimeSpan.FromMilliseconds(100));       // людина набирає швидко
        }

        _store.Searches.ShouldBeEmpty();
        _clock.Advance(TimeSpan.FromMilliseconds(300));           // і зупинилася
        await search.Running;

        _store.Searches.ShouldBe(["кав"]);
        search.Found.ShouldHaveSingleItem().Title.ShouldBe("Купити каву");
    }
}
