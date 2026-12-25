using System.Collections.ObjectModel;
using System.Collections.Specialized;
using GymBooking.Screens.Lab.Step1;

namespace GymBooking.Screens.Lab.Step2;

public class GeneratorTests
{
    [Fact]
    public void Generated_property_notifies_about_itself_and_the_dependent_text()
    {
        var card = new CardGenerated();
        var changed = new List<string?>();
        card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        card.Free = 0;
        card.Free = 0;                            // те саме значення: подій немає

        changed.ShouldBe(["Free", "FreeText"]);
    }

    [Fact]
    public void Command_switches_itself_off_when_there_are_no_places()
    {
        var card = new CardGenerated();
        var label = new TinyLabel(card, nameof(card.FreeText));
        var asked = 0;
        card.BookCommand.CanExecuteChanged += (_, _) => asked++;

        card.BookCommand.CanExecute(null).ShouldBeTrue();
        card.BookCommand.Execute(null);

        label.Text.ShouldBe("Вільно: 0");
        asked.ShouldBe(1);                        // кнопку попросили перепитати
        card.BookCommand.CanExecute(null).ShouldBeFalse();
    }
}

public class CollectionTests
{
    [Fact]
    public void Observable_collection_reports_one_changed_row()
    {
        var rows = new ObservableCollection<string>(["Йога", "Пілатес", "Стретчинг"]);
        var events = new List<NotifyCollectionChangedAction>();
        rows.CollectionChanged += (_, e) => events.Add(e.Action);

        rows[1] = "Пілатес (повне)";

        events.ShouldBe([NotifyCollectionChangedAction.Replace]);   // перемалюють один рядок
    }

    [Fact]
    public void Rebuilding_the_collection_redraws_everything()
    {
        var rows = new ObservableCollection<string>(["Йога", "Пілатес", "Стретчинг"]);
        var events = new List<NotifyCollectionChangedAction>();
        rows.CollectionChanged += (_, e) => events.Add(e.Action);

        rows.Clear();
        foreach (var row in new[] { "Йога", "Пілатес (повне)", "Стретчинг" })
        {
            rows.Add(row);
        }

        events.Count.ShouldBe(4);                                    // очищення і три вставки
    }

    [Fact]
    public void Plain_list_changes_silently()
    {
        object rows = new List<string>();
        (rows is INotifyCollectionChanged).ShouldBeFalse();          // List<T> мовчить
    }
}
