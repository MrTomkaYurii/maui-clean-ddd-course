namespace CourseChecks;

/// <summary>ЛР2 «Сутності й значення» (FRAME §5, §6; конвенції §4.1).</summary>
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
                $"Стан змінюють лише методи з назвами з єдиної мови; для record використовуйте init ({Where}, частина 1, «багата модель»). Властивості:");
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

        Fail.IfAny(problems, $"ЛР2: у src/{Repo.Product}.Domain бракує базових типів за конвенціями FRAME §4.1 (простір SharedKernel; {Where}):");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Сутності()
    {
        var model = DomainModel.Load(2);
        Fail.IfBelow(model.Entities.Count, "Lab2.Entities", "сутностей (неабстрактних нащадків Entity<TId>, разом із коренями агрегатів)",
            $"src/{Repo.Product}.Domain ({Where}, частина 1).", model.Entities.Select(t => t.Name));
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

        Fail.IfAny(problems, $"ЛР2: кожна сутність має строгий ідентифікатор (FRAME §4.1; {Where}, частина 2):");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Value_objects_і_фабрики_з_перевіркою()
    {
        var model = DomainModel.Load(2);
        Fail.IfBelow(model.ValueObjects.Count, "Lab2.ValueObjects",
            "value objects (record/record struct або нащадків ValueObject без властивості Id, крім Id, подій, Error і Result)",
            $"src/{Repo.Product}.Domain ({Where}, частина 1).", model.ValueObjects.Select(t => t.Name));
        Fail.IfBelow(model.ValueObjectsWithFactory.Count, "Lab2.ValueObjectsWithFactory",
            "value objects із фабрикою, що перевіряє інваріант і повертає Result<Тип> (напр. static Result<Email> Create(string value))",
            $"{Where}, частина 1: фабрики з перевірками.", model.ValueObjectsWithFactory.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Каталог_помилок()
    {
        var model = DomainModel.Load(2);
        var entries = model.ErrorCatalogEntries();
        Fail.IfBelow(entries.Count, "Lab2.ErrorCodes",
            "помилок у каталозі (статичних полів/властивостей типу Error або статичних методів, що повертають Error)",
            $"класи на зразок <Контекст>Errors у src/{Repo.Product}.Domain ({Where}, частина 2, каталог помилок).", entries);
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Тести_Domain()
    {
        Fail.Unless(Repo.HasTests("Domain.Tests"), $"ЛР2: немає проєкту tests/{Repo.Product}.Domain.Tests.");
        Fail.IfBelow(Repo.CountTests("Domain.Tests"), "Lab2.DomainTests", $"тестів ([Fact]/[Theory]) у tests/{Repo.Product}.Domain.Tests",
            $"{Where}, частина 2: тести за схемою підготовка-дія-перевірка.");
    }

    [Fact]
    [Trait("Lab", "2")]
    public void ЛР2_Звіт() => Docs.RequireReport(2);
}
