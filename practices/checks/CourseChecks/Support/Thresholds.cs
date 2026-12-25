using System.Text.Json;

namespace CourseChecks.Support;

/// <summary>
/// Пороги KPI лабораторних робіт. Викладач може змінити поріг для конкретної теми файлом
/// checks/thresholds.json у репозиторії студента: { "Lab2.Aggregates": 2 }.
/// Зміну порога студент також записує в звіт docs/labs/lab-0N.md рядком «Погоджено викладачем».
/// </summary>
public static class Thresholds
{
    public static readonly IReadOnlyDictionary<string, int> Defaults = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        // Звіти: щонайменше стільки рядків даних у таблиці KPI docs/labs/lab-0N.md.
        ["Lab1.ReportRows"] = 5, ["Lab2.ReportRows"] = 5, ["Lab3.ReportRows"] = 5, ["Lab4.ReportRows"] = 5,
        ["Lab5.ReportRows"] = 5, ["Lab6.ReportRows"] = 5, ["Lab7.ReportRows"] = 5, ["Lab8.ReportRows"] = 5,

        // ЛР1
        ["Lab1.BusinessRules"] = 10,
        ["Lab1.Invariants"] = 4,
        ["Lab1.Policies"] = 4,
        ["Lab1.GlossaryTerms"] = 25,
        ["Lab1.Contexts"] = 2,
        ["Lab1.ContextCanvases"] = 2,
        ["Lab1.Adr"] = 1,
        ["Lab1.DomainTests"] = 8,

        // ЛР2
        ["Lab2.PublicSetters"] = 0, // це максимум, а не мінімум
        ["Lab2.Entities"] = 3,
        ["Lab2.ValueObjects"] = 6,
        ["Lab2.ValueObjectsWithFactory"] = 3,
        ["Lab2.ErrorCodes"] = 10,
        ["Lab2.Aggregates"] = 3,
        ["Lab2.AggregatesWithChildren"] = 1,
        ["Lab2.StateMachineStates"] = 4,
        ["Lab2.DomainEvents"] = 5,
        ["Lab2.AggregateCanvases"] = 2,
        ["Lab2.DomainTests"] = 50,

        // ЛР3
        ["Lab3.Migrations"] = 1,
        ["Lab3.InfrastructureTests"] = 15,

        // ЛР4
        ["Lab4.ArchitectureTests"] = 6,
        ["Lab4.Adr"] = 3,
        ["Lab4.Commands"] = 6,
        ["Lab4.Queries"] = 3,
        ["Lab4.Repositories"] = 1,
        ["Lab4.Validators"] = 1,
        ["Lab4.PipelineBehaviors"] = 1,
        ["Lab4.EventHandlers"] = 2,
        ["Lab4.ApplicationTests"] = 30,
        ["Lab4.Routes"] = 6,
        ["Lab4.ApiTests"] = 8,

        // ЛР5
        ["Lab5.Screens"] = 5,
        ["Lab5.Components"] = 3,
        ["Lab5.Screenshots"] = 6,

        // ЛР6
        ["Lab6.ViewModels"] = 5,
        ["Lab6.PresentationTests"] = 20,

        // ЛР7
        ["Lab7.ApiTests"] = 16,

        // ЛР8
        ["Lab8.CoverageThreshold"] = 80,
        ["Lab8.Migrations"] = 2,
        ["Lab8.UpgradeTests"] = 1,
    };

    private static readonly Lazy<(Dictionary<string, int> Values, string? Problem)> Overrides = new(Load);

    public static string FilePath => Repo.PathOf("checks", "thresholds.json");

    public static int Get(string key)
    {
        if (!Defaults.TryGetValue(key, out var value))
        {
            throw new InvalidOperationException($"Невідомий ключ порога {key} (помилка в самій перевірці).");
        }

        var (values, problem) = Overrides.Value;
        if (problem is not null)
        {
            throw Fail.Now(problem);
        }

        return values.TryGetValue(key, out var overridden) ? overridden : value;
    }

    /// <summary>Проблеми файлу checks/thresholds.json (невідомі ключі, неправильний формат).</summary>
    public static IReadOnlyList<string> Problems()
    {
        var (values, problem) = Overrides.Value;
        if (problem is not null)
        {
            return [problem];
        }

        return values.Keys.Where(k => !Defaults.ContainsKey(k))
            .Select(k => $"невідомий ключ «{k}» у checks/thresholds.json (можливі: {string.Join(", ", Defaults.Keys.Where(d => d.StartsWith(k.Split('.')[0], StringComparison.Ordinal)).DefaultIfEmpty("див. README"))})")
            .ToList();
    }

    public static IReadOnlyDictionary<string, int> Overridden() => Overrides.Value.Values;

    private static (Dictionary<string, int>, string?) Load()
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        if (!File.Exists(FilePath))
        {
            return (result, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(FilePath), new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (result, "checks/thresholds.json має бути об'єктом JSON: { \"Lab2.Aggregates\": 2 }.");
            }

            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.Number || !property.Value.TryGetInt32(out var number) || number < 0)
                {
                    return (result, $"checks/thresholds.json: значення «{property.Name}» має бути цілим невід'ємним числом.");
                }

                result[property.Name] = number;
            }

            return (result, null);
        }
        catch (JsonException ex)
        {
            return (result, $"checks/thresholds.json не є коректним JSON: {ex.Message}");
        }
    }
}
