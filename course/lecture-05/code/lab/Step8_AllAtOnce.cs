namespace GymBooking.Screens.Lab.Step8;

/// <summary>Список зауважень до форми: перевірки не зупиняються на першій помилці.</summary>
public sealed class Notes
{
    private readonly Dictionary<string, string> _byField = [];

    public IReadOnlyDictionary<string, string> ByField => _byField;

    public bool IsClean => _byField.Count == 0;

    /// <summary>Перше зауваження до поля лишається: людині досить однієї причини за раз.</summary>
    public void Require(bool condition, string field, string message)
    {
        if (!condition)
        {
            _byField.TryAdd(field, message);
        }
    }
}

public static class NewSessionCheck
{
    public static Notes Check(string? trainer, string? hall, TimeSpan? start)
    {
        var notes = new Notes();
        notes.Require(trainer is not null, "Тренер", "Оберіть тренера.");
        notes.Require(hall is not null, "Зал", "Оберіть зал.");
        notes.Require(start is not null, "Час", "Вкажіть час початку.");
        return notes;
    }
}

public class AllAtOnceTests
{
    [Fact]
    public void Empty_form_names_every_field_at_once()
    {
        var notes = NewSessionCheck.Check(trainer: null, hall: null, start: null);

        notes.ByField.Keys.ShouldBe(["Тренер", "Зал", "Час"], ignoreOrder: true);
    }

    [Fact]
    public void Complete_form_has_no_notes() =>
        NewSessionCheck.Check("Олена Коваль", "Зал 2", TimeSpan.FromHours(18)).IsClean.ShouldBeTrue();
}
