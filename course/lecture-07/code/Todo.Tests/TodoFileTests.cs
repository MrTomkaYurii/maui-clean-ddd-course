using Todo.Core;

namespace Todo.Tests;

public sealed class TodoFileTests
{
    // Справжній файл версії 1.0. Його не виправляють: таким він лежить на чужих телефонах.
    private const string Version10 = """
        [{"Id":1,"Title":"! Здати звіт","Due":"2026-12-28","Done":false},
         {"Id":2,"Title":"Купити хліб","Due":null,"Done":true}]
        """;

    [Fact]
    public void File_of_version_1_0_keeps_every_item()
    {
        TodoFile.Read(Version10).ShouldBe(
        [
            new TodoItem(1, "Здати звіт", new DateOnly(2026, 12, 28), Priority: Priority.High),
            new TodoItem(2, "Купити хліб", Done: true),
        ]);
    }

    [Fact]
    public void What_we_write_we_can_read()
    {
        var items = TodoFile.Read(Version10);

        TodoFile.Read(TodoFile.Write(items)).ShouldBe(items);
    }

    [Fact]
    public void File_from_the_future_is_refused_and_not_spoiled()
    {
        Should.Throw<NewerFormatException>(() => TodoFile.Read("""{"format":3,"items":[]}"""))
            .Message.ShouldContain("формат 3");
    }

    [Theory]
    [InlineData("!Зателефонувати", "Зателефонувати", Priority.High)]
    [InlineData("Ура!", "Ура!", Priority.Normal)]
    [InlineData("!!! Паспорт", "Паспорт", Priority.High)]
    public void Only_a_leading_mark_meant_important(string old, string title, Priority priority)
    {
        var item = TodoFile.Read($$"""[{"Id":1,"Title":"{{old}}"}]""").ShouldHaveSingleItem();

        (item.Title, item.Priority).ShouldBe((title, priority));
    }
}
