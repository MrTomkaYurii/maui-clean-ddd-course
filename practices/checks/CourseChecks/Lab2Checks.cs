using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР2 «Модель: сутності, агрегати, події».</summary>
[UpTo(2)]
public sealed class Lab2Checks
{
    private const string Where = "інструкція ЛР2";

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_У_Domain_немає_відкритих_сеттерів()
    {
        var model = DomainModel.Load(2);
        var setters = model.PublicSetters();
        var max = Thresholds.Get("Lab2.PublicSetters");
        if (setters.Count > max)
        {
            Fail.IfAny(setters,
                $"ЛР2: у src/{Repo.Product}.Domain знайдено {setters.Count} відкритих сеттерів (дозволено {max}; поріг Lab2.PublicSetters). " +
                $"Стан змінюють лише методи з назвами з єдиної мови; для record використовуйте init ({Where}, «багата модель»). Властивості:");
        }
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Базові_типи_Entity_Result_Error()
    {
        var model = DomainModel.Load(2);
        var problems = new List<string>();
        if (!model.Types.Any(t => Names.Bare(t) == "Entity" && t.IsAbstract))
        {
            problems.Add("немає абстрактного базового класу Entity<TId>");
        }

        if (model.ErrorType is null)
        {
            problems.Add("немає типу Error(string Code, string Message)");
        }
        else if (model.ErrorType.GetProperty("Code") is null || model.ErrorType.GetProperty("Message") is null)
        {
            problems.Add("тип Error має мати властивості Code і Message");
        }

        if (!model.ResultTypes.Any(t => !t.IsGenericType))
        {
            problems.Add("немає типу Result (без значення)");
        }

        if (!model.ResultTypes.Any(t => t.IsGenericType))
        {
            problems.Add("немає типу Result<T>");
        }

        Fail.IfAny(problems, $"ЛР2: у src/{Repo.Product}.Domain бракує базових типів за домовленостями курсу (простір SharedKernel; {Where}):");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Сутності()
    {
        var model = DomainModel.Load(2);
        Fail.IfBelow(model.Entities.Count, "Lab2.Entities", "сутностей (неабстрактних нащадків Entity<TId>, разом із коренями агрегатів)",
            $"src/{Repo.Product}.Domain ({Where}).", model.Entities.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Строгі_ідентифікатори_для_всіх_сутностей()
    {
        var model = DomainModel.Load(2);
        var problems = new List<string>();
        foreach (var entity in model.Entities)
        {
            var id = DomainModel.IdTypeOf(entity);
            if (id is null)
            {
                problems.Add($"{entity.Name}: не вдалося визначити тип ідентифікатора (успадкуйте Entity<TId>)");
            }
            else if (id.IsPrimitive || id == typeof(Guid) || id == typeof(string) || id.IsEnum)
            {
                problems.Add($"{entity.Name}: ідентифікатор має тип {id.Name}; потрібен строгий тип readonly record struct {entity.Name}Id(Guid Value)");
            }
            else if (!id.IsValueType || !Names.IsRecord(id))
            {
                problems.Add($"{entity.Name}: ідентифікатор {id.Name} має бути readonly record struct");
            }
        }

        Fail.IfAny(problems, $"ЛР2: кожна сутність має строгий ідентифікатор ({Where}):");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Value_objects_і_фабрики_з_перевіркою()
    {
        var model = DomainModel.Load(2);
        Fail.IfBelow(model.ValueObjects.Count, "Lab2.ValueObjects",
            "value objects (record/record struct або нащадків ValueObject без властивості Id, крім Id, подій, Error і Result)",
            $"src/{Repo.Product}.Domain ({Where}).", model.ValueObjects.Select(t => t.Name));
        Fail.IfBelow(model.ValueObjectsWithFactory.Count, "Lab2.ValueObjectsWithFactory",
            "value objects із фабрикою, що перевіряє інваріант і повертає Result<Тип> (напр. static Result<Email> Create(string value))",
            $"{Where}: фабрики з перевірками.", model.ValueObjectsWithFactory.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Каталог_помилок()
    {
        var model = DomainModel.Load(2);
        var entries = model.ErrorCatalogEntries();
        Fail.IfBelow(entries.Count, "Lab2.ErrorCodes",
            "помилок у каталозі (статичних полів/властивостей типу Error або статичних методів, що повертають Error)",
            $"класи на зразок <Контекст>Errors у src/{Repo.Product}.Domain ({Where}, каталог помилок).", entries);
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Агрегати()
    {
        var model = DomainModel.Load(2);
        Fail.IfBelow(model.Aggregates.Count, "Lab2.Aggregates", "агрегатів (неабстрактних нащадків AggregateRoot<TId>)",
            $"src/{Repo.Product}.Domain ({Where}).", model.Aggregates.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Агрегат_із_дочірніми_сутностями()
    {
        var model = DomainModel.Load(2);
        var withChildren = model.AggregatesWithChildren();
        Fail.IfBelow(withChildren.Count, "Lab2.AggregatesWithChildren",
            "агрегатів, що містять дочірні сутності (поле-колекцію або поле типу Entity<TId>, яка не є коренем)",
            $"{Where}: межі узгодженості.", withChildren);
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Скінченний_автомат_станів()
    {
        var model = DomainModel.Load(2);
        var enums = model.Types.Where(t => t.IsEnum)
            .Select(t => (t.Name, Count: Enum.GetNames(t).Length))
            .OrderByDescending(e => e.Count)
            .ToList();
        var max = enums.Count == 0 ? 0 : enums[0].Count;
        Fail.IfBelow(max, "Lab2.StateMachineStates",
            "станів у найбільшому переліку (enum) станів Domain — очікується скінченний автомат",
            $"{Where}: стани й переходи; стан зберігається як enum (або домовлений тип), переходи — методи агрегата.",
            enums.Select(e => $"{e.Name} ({e.Count})"));
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Доменні_події()
    {
        var model = DomainModel.Load(2);
        Fail.IfBelow(model.DomainEvents.Count, "Lab2.DomainEvents", "доменних подій (типів, що реалізують IDomainEvent)",
            $"src/{Repo.Product}.Domain ({Where}).", model.DomainEvents.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Час_лише_параметром_у_Domain()
    {
        Repo.Require("Domain", 2);
        var problems = CurrentTimeUsages(Repo.SrcDir("Domain"));
        Fail.IfAny(problems,
            $"ЛР2: доменна модель не читає годинник сама — час передається параметром ({Where}; лекція 1). Знайдено звернення до поточного часу:");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Канваси_агрегатів_07()
    {
        var text = Docs.Read("docs", "design", "07-aggregate-canvases.md");
        Fail.Unless(text is not null && Docs.Meaningful(text) >= Docs.MinMeaningfulChars,
            $"ЛР2: немає або майже порожній docs/design/07-aggregate-canvases.md ({Where}).");
        Fail.IfBelow(Docs.Headings(text!, 2), "Lab2.AggregateCanvases", "канвасів агрегатів (заголовків «## Назва агрегата»)",
            "docs/design/07-aggregate-canvases.md: окремий розділ ## на кожен агрегат.");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Тести_Domain()
    {
        Fail.Unless(Repo.HasTests("Domain.Tests"), $"ЛР2: немає проєкту tests/{Repo.Product}.Domain.Tests.");
        Fail.IfBelow(Repo.CountTests("Domain.Tests"), "Lab2.DomainTests", $"тестів ([Fact]/[Theory]) у tests/{Repo.Product}.Domain.Tests",
            $"{Where}: кожен інваріант із 09-rules має тест, події й переходи станів теж.");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Звіт() => Docs.RequireReport(2);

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
