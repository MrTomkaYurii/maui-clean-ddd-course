using System.Reflection;

namespace Cafe;

/// <summary>Зміст: усі сторінки застосунку. Дотик відкриває приклад.</summary>
public sealed class ContentsPage : ContentPage
{
    public ContentsPage()
    {
        Title = "Кав'ярня: елементи MAUI";
        var list = new CollectionView
        {
            SelectionMode = SelectionMode.Single,
            ItemsSource = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => t.Namespace == "Cafe.Pages" && t.IsSubclassOf(typeof(Page)))
                .Select(t => t.Name).Order().ToList(),
        };
        list.SelectionChanged += (_, e) =>
        {
            if (e.CurrentSelection is [string name])
            {
                Window!.Page = App.Create(name);
            }
        };
        Content = list;
    }
}
