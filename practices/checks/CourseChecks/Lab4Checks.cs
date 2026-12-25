using System.Reflection;
using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР4 «Архітектура і бекенд»: каркас, порти, сценарії, конвеєр MediatR, слухачі подій, outbox, сервер.</summary>
[UpTo(4)]
public sealed class Lab4Checks
{
    private const string Where = "інструкція ЛР4";

    private static readonly string[] Ef = ["Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite", "SQLitePCL"];
    private static readonly string[] Ui = ["Microsoft.Maui", "CommunityToolkit.Maui"];

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Проєкти_шарів_у_src()
    {
        var p = Repo.Product;
        Fail.IfAny(
            Repo.CoreLayers.Where(l => !Repo.HasSrc(l)).Select(l => $"src/{p}.{l}/{p}.{l}.csproj — немає"),
            $"ЛР4: потрібні проєкти Domain, Application та Infrastructure ({Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Посилання_між_проєктами_в_csproj()
    {
        var p = Repo.Product;
        var expected = new Dictionary<string, string[]>
        {
            ["Domain"] = [],
            ["Application"] = [$"{p}.Domain"],
            ["Infrastructure"] = [$"{p}.Application"],
        };

        var problems = new List<string>();
        foreach (var (layer, allowed) in expected)
        {
            if (!Repo.HasSrc(layer))
            {
                problems.Add($"src/{p}.{layer} — проєкту немає");
                continue;
            }

            var actual = Repo.ProjectReferences(Repo.CsprojOf(layer));
            problems.AddRange(actual.Except(allowed, StringComparer.Ordinal)
                .Select(r => $"{p}.{layer} → {r}: заборонене посилання (дозволено: {(allowed.Length == 0 ? "жодного" : string.Join(", ", allowed))})"));
            problems.AddRange(allowed.Except(actual, StringComparer.Ordinal)
                .Select(r => $"{p}.{layer} → {r}: бракує обов'язкового посилання"));
        }

        Fail.IfAny(problems,
            $"ЛР4: посилання ProjectReference мають іти лише всередину: Domain ← Application ← Infrastructure " +
            $"({Where}, архітектурні тести). Порушення:");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Правило_залежностей_за_збірками()
    {
        var p = Repo.Product;
        var rules = new (string Layer, string[] Forbidden)[]
        {
            ("Domain", [$"{p}.Application", $"{p}.Infrastructure", $"{p}.Presentation", $"{p}.Maui", .. Ef, .. Ui, "CommunityToolkit.Mvvm"]),
            ("Application", [$"{p}.Infrastructure", $"{p}.Presentation", $"{p}.Maui", .. Ef, .. Ui, "CommunityToolkit.Mvvm"]),
            ("Infrastructure", [$"{p}.Presentation", $"{p}.Maui", .. Ui, "CommunityToolkit.Mvvm"]),
        };

        var problems = new List<string>();
        foreach (var (layer, forbidden) in rules)
        {
            // Відсутній шар не ховає порушень в інших шарах: перевіряємо всі наявні й називаємо відсутні.
            if (!Repo.HasSrc(layer))
            {
                problems.Add($"[{layer}] немає проєкту src/{p}.{layer}: для ЛР4 він обов'язковий");
                continue;
            }

            var assembly = Repo.Require(layer, 4);
            problems.AddRange(Arch.Violations(assembly, forbidden).Select(v => $"[{layer}] {v}"));
        }

        Fail.IfAny(problems,
            $"ЛР4: правило залежностей порушено (NetArchTest за іменами збірок; {Where}). Тип → заборонений простір імен:");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Application_не_знає_EF_Core_SQLite_і_MAUI()
    {
        var p = Repo.Product;
        var assembly = Repo.Require("Application", 4);
        var problems = new List<string>();
        problems.AddRange(Repo.PackageReferences(Repo.CsprojOf("Application"))
            .Where(pkg => Ef.Concat(Ui).Any(f => pkg.StartsWith(f, StringComparison.OrdinalIgnoreCase)) || pkg.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
            .Select(pkg => $"src/{p}.Application/{p}.Application.csproj: пакет {pkg}"));
        problems.AddRange(Arch.ReferencedAssemblies(assembly, [.. Ef, .. Ui])
            .Select(a => $"збірка {p}.Application посилається на {a}"));
        Fail.IfAny(problems, $"ЛР4: шар застосунку не залежить від бази даних і інтерфейсу ({Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Порти_мають_дві_реалізації()
    {
        var model = DomainModel.Load(4);
        var application = Repo.Require("Application", 4);
        var infrastructure = Repo.Require("Infrastructure", 4);
        var ports = Repo.TypesOf(application).Concat(model.Types)
            .Where(t => t.IsInterface && (Names.Bare(t).EndsWith("Repository", StringComparison.Ordinal) || t.Name == "IUnitOfWork"))
            .ToList();
        Fail.Unless(ports.Any(t => t.Name != "IUnitOfWork"),
            $"ЛР4: у src/{Repo.Product}.Application немає жодного порту I<Агрегат>Repository ({Where}).");
        Fail.Unless(ports.Any(t => t.Name == "IUnitOfWork"),
            $"ЛР4: у src/{Repo.Product}.Application немає порту одиниці роботи IUnitOfWork ({Where}).");

        // Друга реалізація (сховище в пам'яті) служить тестам, тож може лежати і в тестовому проєкті: шукаємо її в тексті.
        var infrastructureTypes = Repo.TypesOf(infrastructure).Where(t => t.IsClass && !t.IsAbstract).ToList();
        var sources = Repo.CsFiles(Repo.SrcDir("Infrastructure")).Concat(Repo.CsFiles(Repo.PathOf("tests"))).Select(Repo.CodeWithoutComments).ToList();
        var problems = new List<string>();
        foreach (var port in ports)
        {
            var working = infrastructureTypes.Where(c => c.GetInterfaces().Any(i => (i.IsGenericType ? i.GetGenericTypeDefinition() : i) == port)).Select(c => c.Name).ToList();
            if (working.Count == 0)
            {
                problems.Add($"{port.Name}: немає реалізації в src/{Repo.Product}.Infrastructure");
                continue;
            }

            var declared = sources.SelectMany(s => Regex.Matches(s, $@"\bclass\s+(\w+)[^{{;]*?:[^{{;]*\b{Names.Bare(port)}\b").Select(m => m.Groups[1].Value)).Distinct();
            if (declared.Concat(working).Distinct().Count() < 2)
            {
                problems.Add($"{port.Name}: лише одна реалізація ({string.Join(", ", working)}), бракує сховища в пам'яті");
            }
        }

        Fail.IfAny(problems, $"ЛР4: кожен порт збереження має дві реалізації: на EF Core в Infrastructure і в пам'яті для тестів ({Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Архітектурні_тести()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("ArchitectureTests"),
            $"ЛР4: немає проєкту tests/{p}.ArchitectureTests/{p}.ArchitectureTests.csproj ({Where}).");
        Fail.IfBelow(Repo.CountTests("ArchitectureTests"), "Lab4.ArchitectureTests", $"архітектурних тестів у tests/{p}.ArchitectureTests",
            $"{Where}: NetArchTest для кожного шару + перевірка посилань у .csproj.");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Конвеєр_CI()
    {
        var text = Repo.WorkflowText();
        Fail.Unless(text.Length > 0,
            $"ЛР4: немає файлу конвеєра .github/workflows/ci.yml ({Where}).");
        Fail.Unless(Regex.IsMatch(text, @"\bdotnet\b") && Regex.IsMatch(text, @"\bdotnet\s+(test|run)\b"),
            "ЛР4: конвеєр у .github/workflows має збирати й запускати тести: очікується крок з «dotnet test» або «dotnet run» " +
            $"(у т. ч. цієї перевірки: dotnet run --project checks/CourseChecks). Див. {Where}, CI.");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_ADR()
    {
        var adr = Docs.AdrFiles();
        Fail.IfBelow(adr.Count, "Lab4.Adr", "рішень ADR у docs/adr", $"docs/adr/000N-*.md ({Where}: рішення щодо архітектури).", adr);
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Прототип_усе_в_одному_методі()
    {
        var dir = Repo.PathOf("prototype");
        var files = Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Where(f => !Repo.IsBuildOutput(f)).ToList()
            : [];
        Fail.Unless(files.Any(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)),
            $"ЛР4: тека prototype/ порожня або її немає. Частина 1 ЛР4 — навмисний прототип «усе в одному методі» у prototype/{Repo.Product}.Prototype ({Where}).");

        var problems = new List<string>();
        foreach (var csproj in files.Where(f => f.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)))
        {
            problems.AddRange(Repo.ProjectReferences(csproj).Select(r => $"{Repo.Relative(csproj)} посилається на {r}"));
        }

        var slnx = Repo.PathOf($"{Repo.Product}.slnx");
        if (File.Exists(slnx) && File.ReadAllText(slnx).Contains("prototype/", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"{Repo.Product}.slnx містить проєкт із prototype/");
        }

        Fail.IfAny(problems,
            $"ЛР4: прототип навмисно ізольований: без ProjectReference і поза рішенням, щоб не зачепити правило залежностей ({Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Вимоги_до_якості()
    {
        Fail.IfAny(Docs.MissingOrEmpty(["docs/quality.md"], 150),
            $"ЛР4: потрібен docs/quality.md — таблиця сценаріїв атрибутів якості з мірою і способом перевірки ({Where}):");
        Fail.Unless(Docs.FilledRows(Docs.Read("docs", "quality.md")!) >= 3,
            $"ЛР4: у docs/quality.md менше трьох заповнених рядків таблиці сценаріїв якості ({Where}).");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Команди()
    {
        var handlers = Handlers.Load(4);
        Fail.IfBelow(handlers.Commands.Count, "Lab4.Commands",
            "різних команд (типів TCommand у реалізаціях ICommandHandler<TCommand> / ICommandHandler<TCommand, TResult>)",
            $"src/{Repo.Product}.Application ({Where}).", handlers.Commands.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Запити()
    {
        var handlers = Handlers.Load(4);
        Fail.IfBelow(handlers.Queries.Count, "Lab4.Queries", "різних запитів (типів TQuery у реалізаціях IQueryHandler<TQuery, TResult>)",
            $"src/{Repo.Product}.Application ({Where}).", handlers.Queries.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Запити_повертають_DTO_а_не_агрегати()
    {
        var handlers = Handlers.Load(4);
        var model = DomainModel.Load(4);
        var forbidden = model.Entities.ToHashSet();
        var problems = new List<string>();
        foreach (var (handler, result) in handlers.QueryResults)
        {
            var leaked = Names.Flatten(result).Where(forbidden.Contains).Select(t => t.Name).Distinct().ToList();
            if (leaked.Count > 0)
            {
                problems.Add($"{handler.Name}: результат {Names.Short(result)} містить {string.Join(", ", leaked)}");
            }
        }

        Fail.IfAny(problems,
            $"ЛР4: запит повертає DTO (record з потрібними екрану полями), а не агрегат чи сутність — інакше інтерфейс зможе змінювати модель в обхід сценаріїв ({Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Репозиторії_лише_для_коренів_агрегатів()
    {
        var model = DomainModel.Load(4);
        var application = Repo.Require("Application", 4);
        var aggregates = model.Aggregates.Select(a => a.Name).ToHashSet(StringComparer.Ordinal);
        var repositories = Repo.TypesOf(application).Concat(model.Types)
            .Where(t => t.IsInterface && t.Name.StartsWith('I') && Names.Bare(t).EndsWith("Repository", StringComparison.Ordinal) &&
                        Names.Bare(t).Length > "IRepository".Length)
            .ToList();

        Fail.IfBelow(repositories.Count, "Lab4.Repositories", "інтерфейсів репозиторіїв I<Агрегат>Repository",
            $"порти в src/{Repo.Product}.Application (або Domain) ({Where}).", repositories.Select(r => r.Name));

        var problems = repositories
            .Select(r => (Repo: r.Name, Target: Names.Bare(r)[1..^"Repository".Length]))
            .Where(x => !aggregates.Contains(x.Target))
            .Select(x => $"{x.Repo}: {x.Target} не є коренем агрегата (нащадком AggregateRoot<TId>)")
            .ToList();
        Fail.IfAny(problems,
            $"ЛР4: репозиторій існує лише для кореня агрегата; дочірні сутності завантажуються і зберігаються разом із коренем ({Where}). Корені: {string.Join(", ", aggregates)}. Порушення:");

        var badMethods = repositories
            .SelectMany(r => r.GetMethods().Select(m => (Repo: r, Method: m)))
            .Where(x => x.Method.Name.StartsWith("Update", StringComparison.Ordinal) ||
                        Names.Flatten(x.Method.ReturnType).Any(t => Names.Bare(t) == "IQueryable"))
            .Select(x => $"{x.Repo.Name}.{x.Method.Name}: {(x.Method.Name.StartsWith("Update", StringComparison.Ordinal) ? "метод Update (зміни відстежує одиниця роботи)" : "повертає IQueryable (запит протікає за межі порту)")}");
        Fail.IfAny(badMethods,
            $"ЛР4: репозиторій — колекція агрегатів: Get/Add/Remove за ідентифікатором, без IQueryable і без Update ({Where}):");

        Fail.Unless(Repo.TypesOf(application).Any(t => t.IsInterface && t.Name == "IUnitOfWork"),
            $"ЛР4: у src/{Repo.Product}.Application немає порту одиниці роботи IUnitOfWork ({Where}).");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Валідація_в_конвеєрі()
    {
        var handlers = Handlers.Load(4);
        var validators = Repo.TypesOf(Repo.Require("Application", 4))
            .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition && Names.Implements(t, "IValidator"))
            .ToList();
        Fail.IfBelow(validators.Count, "Lab4.Validators", "валідаторів (реалізацій IValidator<T>)",
            $"{Where}: валідація форми до обробника.", validators.Select(t => t.Name));
        Fail.IfAny(validators
                .SelectMany(v => v.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => (v, p)))
                .Where(x => Names.Bare(x.p.ParameterType).EndsWith("Repository", StringComparison.Ordinal) || x.p.ParameterType.Name == "IUnitOfWork")
                .Select(x => $"{x.v.Name}({x.p.ParameterType.Name} {x.p.Name})"),
            $"ЛР4: валідатор перевіряє лише форму запиту і не ходить у сховище; правила, що потребують даних, — у домені або обробнику ({Where}):");
        Fail.IfBelow(handlers.Behaviors.Count, "Lab4.PipelineBehaviors",
            "поведінок конвеєра (клас реалізує IPipelineBehavior<TRequest, TResponse> з MediatR)",
            $"{Where}: централізована валідація.", handlers.Behaviors.Select(t => Names.Bare(t)));
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Слухачі_доменних_подій()
    {
        var handlers = Handlers.Load(4);
        Fail.IfBelow(handlers.EventHandlers.Count, "Lab4.EventHandlers", "слухачів доменних подій (пар «клас, подія» у реалізаціях IDomainEventHandler<TEvent>)",
            $"{Where}: узгодженість у кінцевому підсумку.", handlers.EventHandlers);
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Час_як_порт_у_Application()
    {
        Repo.Require("Application", 4);
        Fail.IfAny(Lab2Checks.CurrentTimeUsages(Repo.SrcDir("Application")),
            $"ЛР4: сценарії отримують час через порт (TimeProvider або власний інтерфейс годинника), а не читають DateTime.Now ({Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Сценарії_використання_08()
    {
        Fail.IfAny(Docs.MissingOrEmpty(["docs/design/08-use-cases.md"]),
            $"ЛР4: потрібен каталог сценаріїв використання ({Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Тести_Application()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Application.Tests"), $"ЛР4: немає проєкту tests/{p}.Application.Tests/{p}.Application.Tests.csproj.");
        Fail.IfBelow(Repo.CountTests("Application.Tests"), "Lab4.ApplicationTests", $"тестів у tests/{p}.Application.Tests",
            $"{Where}: тести сценаріїв і контрактні тести репозиторіїв.");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Вихідна_скринька()
    {
        var infrastructure = Repo.Require("Infrastructure", 4);
        Fail.Unless(Repo.TypesOf(infrastructure).Any(t => t.Name.Contains("Outbox", StringComparison.OrdinalIgnoreCase)),
            $"ЛР4: у src/{Repo.Product}.Infrastructure немає типів outbox (назва містить Outbox): подія має зберігатися в тій самій транзакції, що й зміна ({Where}).");
        var outboxTests = Repo.CsFiles(Repo.TestsDir("Infrastructure.Tests")).Concat(Repo.CsFiles(Repo.TestsDir("Application.Tests")))
            .Any(f => Repo.CodeWithoutComments(f).Contains("Outbox", StringComparison.OrdinalIgnoreCase));
        Fail.Unless(outboxTests,
            $"ЛР4: у тестах немає жодної згадки Outbox: доставка після збою і повтор мають бути перевірені ({Where}).");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Проєкт_Web_API()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasSrc("Api"), $"Немає проєкту src/{p}.Api/{p}.Api.csproj: для ЛР4 він обов'язковий ({Where}).");
        Fail.IfAny(Repo.ProjectReferences(Repo.CsprojOf("Api")).Except([$"{p}.Application", $"{p}.Infrastructure"], StringComparer.Ordinal)
                .Select(r => $"{p}.Api → {r}"),
            $"ЛР4: сервер є коренем композиції і посилається лише на Application та Infrastructure ({Where}). Зайві посилання:");

        var files = Repo.CsFiles(Repo.SrcDir("Api")).Select(f => (Path: f, Code: Repo.CodeWithoutComments(f))).ToList();
        var routes = files.Sum(f => Regex.Matches(f.Code, @"\.\s*Map(Get|Post|Put|Patch|Delete)\s*(<[^>]*>)?\s*\(").Count);
        Fail.IfBelow(routes, "Lab4.Routes", $"маршрутів (MapGet, MapPost, MapPut, MapPatch, MapDelete) у src/{p}.Api", $"{Where}, таблиця маршрутів.");

        // Перевірка здоров'я (ЛР8) має право питати базу напряму; маршрути — ні.
        Fail.IfAny(files.Where(f => !f.Code.Contains("IHealthCheck", StringComparison.Ordinal) && Regex.IsMatch(f.Code, @"\b\w*DbContext\b"))
                .Select(f => Repo.Relative(f.Path)),
            $"ЛР4: маршрут лише перекладає HTTP у команду чи запит і передає диспетчеру; до DbContext він не звертається ({Where}). Знайдено в:");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Тести_крізь_HTTP()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Api.Tests"), $"ЛР4: немає проєкту tests/{p}.Api.Tests/{p}.Api.Tests.csproj.");
        Fail.IfBelow(Repo.CountTests("Api.Tests"), "Lab4.ApiTests", $"тестів у tests/{p}.Api.Tests",
            $"{Where}: успіх, кожен вид відмови, доступ до чужих даних.");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Звіт() => Docs.RequireReport(4);
}

/// <summary>Обробники сценаріїв у Application та Infrastructure (за назвами інтерфейсів).</summary>
internal sealed class Handlers
{
    public List<Type> Commands { get; } = [];

    public List<Type> Queries { get; } = [];

    public List<(Type Handler, Type Result)> QueryResults { get; } = [];

    public List<Type> Behaviors { get; } = [];

    public List<string> EventHandlers { get; } = [];

    public static Handlers Load(int lab)
    {
        var assemblies = new List<Assembly> { Repo.Require("Application", lab) };
        if (Repo.HasSrc("Infrastructure") && Repo.TryLoad($"{Repo.Product}.Infrastructure") is { } infrastructure)
        {
            assemblies.Add(infrastructure);
        }

        var h = new Handlers();
        foreach (var t in assemblies.SelectMany(Repo.TypesOf).Where(t => t.IsClass && !t.IsAbstract))
        {
            var isBehavior = IsBehavior(t);
            if (isBehavior)
            {
                h.Behaviors.Add(t);
            }

            if (!t.IsGenericTypeDefinition && !isBehavior)
            {
                // Слухач — пара «клас-обробник, подія»: один клас може реагувати на кілька подій.
                h.EventHandlers.AddRange(Names.InterfacesNamed(t, "IDomainEventHandler")
                    .Select(i => $"{t.Name}<{string.Join(", ", i.GetGenericArguments().Select(a => a.Name))}>"));
            }

            if (isBehavior || t.IsGenericTypeDefinition)
            {
                continue;
            }

            foreach (var i in Names.InterfacesNamed(t, "ICommandHandler"))
            {
                AddClosed(h.Commands, i.GetGenericArguments().FirstOrDefault());
            }

            foreach (var i in Names.InterfacesNamed(t, "IQueryHandler"))
            {
                var args = i.GetGenericArguments();
                AddClosed(h.Queries, args.FirstOrDefault());
                if (args.Length > 1)
                {
                    h.QueryResults.Add((t, args[1]));
                }
            }
        }

        return h;
    }

    private static void AddClosed(List<Type> list, Type? type)
    {
        if (type is { IsGenericParameter: false } && !list.Contains(type))
        {
            list.Add(type);
        }
    }

    private static bool IsBehavior(Type t) => Names.InterfacesNamed(t, "IPipelineBehavior").Any();
}
