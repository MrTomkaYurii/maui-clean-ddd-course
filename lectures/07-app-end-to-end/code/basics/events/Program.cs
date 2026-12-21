using System.Text.Json;

// Рядок, який записала версія 1.0 і який досі чекає доставки в базі планшета.
var old = """{"Member":"Олена","SessionDate":"2027-02-02"}""";

var added = JsonSerializer.Deserialize<AttendedAdded>(old)!;
Console.WriteLine($"Поле додали:        дата {added.SessionDate}, година {added.StartTime?.ToString() ?? "невідома"}");

var renamed = JsonSerializer.Deserialize<AttendedRenamed>(old)!;
Console.WriteLine($"Поле перейменували: дата {renamed.VisitDate}, година {renamed.StartTime?.ToString() ?? "невідома"}");

try
{
    JsonSerializer.Deserialize<AttendedStrict>(old);
}
catch (JsonException ex)
{
    Console.WriteLine($"Поле обов'язкове:   {ex.GetType().Name}");
}

/// <summary>Сумісна зміна: нове поле необов'язкове.</summary>
public sealed record AttendedAdded(string Member, DateOnly SessionDate, TimeOnly? StartTime = null);

/// <summary>Несумісна зміна: SessionDate перейменували на VisitDate.</summary>
public sealed record AttendedRenamed(string Member, DateOnly VisitDate, TimeOnly? StartTime = null);

/// <summary>Несумісна зміна: нове поле обов'язкове.</summary>
public sealed record AttendedStrict(string Member, DateOnly SessionDate)
{
    public required TimeOnly StartTime { get; init; }
}
