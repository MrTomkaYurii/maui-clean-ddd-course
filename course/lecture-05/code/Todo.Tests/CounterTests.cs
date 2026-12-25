using System.ComponentModel;
using Todo.Core;

namespace Todo.Tests;

public class CounterTests
{
    [Fact]
    public void Count_change_is_announced_together_with_its_text()
    {
        var counter = new CounterByHand();
        var heard = Listen(counter);

        counter.AddCommand.Execute(null);

        heard.ShouldBe([nameof(counter.Count), nameof(counter.CountText)]);
    }

    [Fact]
    public void Generated_counter_behaves_like_the_one_written_by_hand()
    {
        var counter = new CounterViewModel();
        var heard = Listen(counter);

        counter.AddCommand.Execute(null);

        heard.ShouldBe([nameof(counter.Count), nameof(counter.CountText)]);
        counter.CountText.ShouldBe("Зроблено справ: 1");
    }

    [Fact]
    public void After_three_the_button_switches_itself_off()
    {
        var counter = new CounterViewModel();
        for (var i = 0; i < 3; i++) counter.AddCommand.Execute(null);

        counter.AddCommand.CanExecute(null).ShouldBeFalse();
    }

    private static List<string?> Listen(INotifyPropertyChanged source)
    {
        var heard = new List<string?>();
        source.PropertyChanged += (_, e) => heard.Add(e.PropertyName);
        return heard;
    }
}
