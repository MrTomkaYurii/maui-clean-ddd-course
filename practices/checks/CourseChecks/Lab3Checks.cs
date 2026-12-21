using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР3 «Агрегати, події, сервіси» (FRAME §5, §6).</summary>
[UpTo(3)]
public sealed class Lab3Checks
{
    private const string Where = "інструкція ЛР3";

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Агрегати()
    {
        var model = DomainModel.Load(3);
        Fail.IfBelow(model.Aggregates.Count, "Lab3.Aggregates", "агрегатів (неабстрактних нащадків AggregateRoot<TId>)",
            $"src/{Repo.Product}.Domain ({Where}, частина 1; конвенція FRAME §4.1).", model.Aggregates.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Агрегат_із_дочірніми_сутностями()
    {
        var model = DomainModel.Load(3);
        var withChildren = model.AggregatesWithChildren();
        Fail.IfBelow(withChildren.Count, "Lab3.AggregatesWithChildren",
            "агрегатів, що містять дочірні сутності (поле-колекцію або поле типу Entity<TId>, яка не є коренем)",
            $"{Where}, частина 1: межі узгодженості.", withChildren);
    }

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Скінченний_автомат_станів()
    {
        var model = DomainModel.Load(3);
        var enums = model.Types.Where(t => t.IsEnum)
            .Select(t => (t.Name, Count: Enum.GetNames(t).Length))
            .OrderByDescending(e => e.Count)
            .ToList();
        var max = enums.Count == 0 ? 0 : enums[0].Count;
        Fail.IfBelow(max, "Lab3.StateMachineStates",
            "станів у найбільшому переліку (enum) станів Domain — очікується скінченний автомат",
            $"{Where}, частина 1: стани й переходи; стан зберігається як enum (або домовлений тип), переходи — методи агрегата.",
            enums.Select(e => $"{e.Name} ({e.Count})"));
    }

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Доменні_події()
    {
        var model = DomainModel.Load(3);
        Fail.IfBelow(model.DomainEvents.Count, "Lab3.DomainEvents", "доменних подій (типів, що реалізують IDomainEvent)",
            $"src/{Repo.Product}.Domain ({Where}, частина 2; конвенція FRAME §4.1).", model.DomainEvents.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Час_лише_параметром_у_Domain()
    {
        Repo.Require("Domain", 3);
        var problems = CurrentTimeUsages(Repo.SrcDir("Domain"));
        Fail.IfAny(problems,
            $"ЛР3: доменна модель не читає годинник сама — час передається параметром ({Where}, частина 1; лекція 2). Знайдено звернення до поточного часу:");
    }

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Канваси_агрегатів_07()
    {
        var text = Docs.Read("docs", "design", "07-aggregate-canvases.md");
        Fail.Unless(text is not null && Docs.Meaningful(text) >= Docs.MinMeaningfulChars,
            $"ЛР3: немає або майже порожній docs/design/07-aggregate-canvases.md ({Where}, частина 2).");
        Fail.IfBelow(Docs.Headings(text!, 2), "Lab3.AggregateCanvases", "канвасів агрегатів (заголовків «## Назва агрегата»)",
            "docs/design/07-aggregate-canvases.md: окремий розділ ## на кожен агрегат.");
    }

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Тести_Domain()
    {
        Fail.Unless(Repo.HasTests("Domain.Tests"), $"ЛР3: немає проєкту tests/{Repo.Product}.Domain.Tests.");
        Fail.IfBelow(Repo.CountTests("Domain.Tests"), "Lab3.DomainTests", $"тестів ([Fact]/[Theory]) у tests/{Repo.Product}.Domain.Tests",
            $"{Where}: кожен інваріант із 09-rules має тест, події й переходи станів теж.");
    }

    [Fact]
    [Trait("Lab", "3")]
    public void ЛР3_Звіт() => Docs.RequireReport(3);

    internal static IReadOnlyList<string> CurrentTimeUsages(string dir)
    {
        var pattern = new Regex(@"\b(DateTime|DateTimeOffset)\s*\.\s*(Now|UtcNow|Today)\b");
        var problems = new List<string>();
        foreach (var file in Repo.CsFiles(dir))
        {
            var lines = Repo.CodeWithoutComments(file).Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var m = pattern.Match(lines[i]);
                if (m.Success)
                {
                    problems.Add($"{Repo.Relative(file)}:{i + 1}: {m.Value}");
                }
            }
        }

        return problems;
    }
}
