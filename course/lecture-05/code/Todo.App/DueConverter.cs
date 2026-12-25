using System.Globalization;

namespace Todo.App;

public sealed record SampleTodo(string Title, DateOnly Due, string? Note);

/// <summary>Дата стає словом: «сьогодні», «завтра» або число.</summary>
public sealed class DueConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DateOnly due) return "Без терміну";

        return (due.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber) switch
        {
            < 0 => "Прострочено",
            0 => "Сьогодні",
            1 => "Завтра",
            _ => due.ToString("d MMMM", culture),
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Дату зі слова не відновити.");
}
