using System.Reflection;

namespace CourseChecks;

/// <summary>ЛР5 «Сценарії використання»: обробники, репозиторії, декоратори, слухачі подій (FRAME §4.1, §6).</summary>
[UpTo(5)]
public sealed class Lab5Checks
{
    private const string Where = "інструкція ЛР5";

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Команди()
    {
        var handlers = Handlers.Load(5);
        Fail.IfBelow(handlers.Commands.Count, "Lab5.Commands",
            "різних команд (типів TCommand у реалізаціях ICommandHandler<TCommand> / ICommandHandler<TCommand, TResult>)",
            $"src/{Repo.Product}.Application ({Where}, частина 1; конвенція FRAME §4.1).", handlers.Commands.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Запити()
    {
        var handlers = Handlers.Load(5);
        Fail.IfBelow(handlers.Queries.Count, "Lab5.Queries", "різних запитів (типів TQuery у реалізаціях IQueryHandler<TQuery, TResult>)",
            $"src/{Repo.Product}.Application ({Where}, частина 1).", handlers.Queries.Select(t => t.Name));
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Запити_повертають_DTO_а_не_агрегати()
    {
        var handlers = Handlers.Load(5);
        var model = DomainModel.Load(5);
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
            $"ЛР5: запит повертає DTO (record з потрібними екрану полями), а не агрегат чи сутність — інакше інтерфейс зможе змінювати модель в обхід сценаріїв ({Where}, частина 1):");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Репозиторії_лише_для_коренів_агрегатів()
    {
        var model = DomainModel.Load(5);
        var application = Repo.Require("Application", 5);
        var aggregates = model.Aggregates.Select(a => a.Name).ToHashSet(StringComparer.Ordinal);
        var repositories = Repo.TypesOf(application).Concat(model.Types)
            .Where(t => t.IsInterface && t.Name.StartsWith('I') && Names.Bare(t).EndsWith("Repository", StringComparison.Ordinal) &&
                        Names.Bare(t).Length > "IRepository".Length)
            .ToList();

        Fail.IfBelow(repositories.Count, "Lab5.Repositories", "інтерфейсів репозиторіїв I<Агрегат>Repository",
            $"порти в src/{Repo.Product}.Application (або Domain) ({Where}, частина 1; FRAME §4.1).", repositories.Select(r => r.Name));

        var problems = repositories
            .Select(r => (Repo: r.Name, Target: Names.Bare(r)[1..^"Repository".Length]))
            .Where(x => !aggregates.Contains(x.Target))
            .Select(x => $"{x.Repo}: {x.Target} не є коренем агрегата (нащадком AggregateRoot<TId>)")
            .ToList();
        Fail.IfAny(problems,
            $"ЛР5: репозиторій існує лише для кореня агрегата; дочірні сутності завантажуються і зберігаються разом із коренем ({Where}). Корені: {string.Join(", ", aggregates)}. Порушення:");

        var badMethods = repositories
            .SelectMany(r => r.GetMethods().Select(m => (Repo: r, Method: m)))
            .Where(x => x.Method.Name.StartsWith("Update", StringComparison.Ordinal) ||
                        Names.Flatten(x.Method.ReturnType).Any(t => Names.Bare(t) == "IQueryable"))
            .Select(x => $"{x.Repo.Name}.{x.Method.Name}: {(x.Method.Name.StartsWith("Update", StringComparison.Ordinal) ? "метод Update (зміни відстежує одиниця роботи)" : "повертає IQueryable (запит протікає за межі порту)")}");
        Fail.IfAny(badMethods,
            $"ЛР5: репозиторій — колекція агрегатів: Get/Add/Remove за ідентифікатором, без IQueryable і без Update ({Where}, KPI 5):");

        Fail.Unless(Repo.TypesOf(application).Any(t => t.IsInterface && t.Name == "IUnitOfWork"),
            $"ЛР5: у src/{Repo.Product}.Application немає порту одиниці роботи IUnitOfWork (FRAME §4.1; {Where}).");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Валідатор_декоратор()
    {
        var handlers = Handlers.Load(5);
        var validators = Repo.TypesOf(Repo.Require("Application", 5))
            .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition && Names.Implements(t, "IValidator"))
            .ToList();
        Fail.IfBelow(validators.Count, "Lab5.Validators", "валідаторів (реалізацій IValidator<T>)",
            $"{Where}, частина 2: валідація форми до обробника.", validators.Select(t => t.Name));
        Fail.IfAny(validators
                .SelectMany(v => v.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => (v, p)))
                .Where(x => Names.Bare(x.p.ParameterType).EndsWith("Repository", StringComparison.Ordinal) || x.p.ParameterType.Name == "IUnitOfWork")
                .Select(x => $"{x.v.Name}({x.p.ParameterType.Name} {x.p.Name})"),
            $"ЛР5: валідатор перевіряє лише форму запиту і не ходить у сховище; правила, що потребують даних, — у домені або обробнику ({Where}, KPI 9):");
        Fail.IfBelow(handlers.Decorators.Count, "Lab5.ValidatorDecorators",
            "декораторів обробників (клас реалізує ICommandHandler/IQueryHandler і отримує в конструкторі інший обробник того самого інтерфейсу)",
            $"{Where}, частина 2: валідація декоратором.", handlers.Decorators.Select(t => Names.Bare(t)));
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Слухачі_доменних_подій()
    {
        var handlers = Handlers.Load(5);
        Fail.IfBelow(handlers.EventHandlers.Count, "Lab5.EventHandlers", "слухачів доменних подій (пар «клас, подія» у реалізаціях IDomainEventHandler<TEvent>)",
            $"{Where}, частина 2: узгодженість у кінцевому підсумку.", handlers.EventHandlers);
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Час_як_порт_у_Application()
    {
        Repo.Require("Application", 5);
        Fail.IfAny(Lab3Checks.CurrentTimeUsages(Repo.SrcDir("Application")),
            $"ЛР5: сценарії отримують час через порт (TimeProvider або власний інтерфейс годинника), а не читають DateTime.Now ({Where}, частина 1):");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Сценарії_використання_08()
    {
        Fail.IfAny(Docs.MissingOrEmpty(["docs/design/08-use-cases.md"]),
            $"ЛР5: потрібен каталог сценаріїв використання ({Where}; FRAME §3):");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Тести_Application()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Application.Tests"), $"ЛР5: немає проєкту tests/{p}.Application.Tests/{p}.Application.Tests.csproj (FRAME §3).");
        Fail.IfBelow(Repo.CountTests("Application.Tests"), "Lab5.ApplicationTests", $"тестів у tests/{p}.Application.Tests",
            $"{Where}, частина 2: тести сценаріїв і контрактні тести репозиторіїв.");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Звіт() => Docs.RequireReport(5);
}

/// <summary>Обробники сценаріїв у Application та Infrastructure (за назвами інтерфейсів, FRAME §4.1).</summary>
internal sealed class Handlers
{
    private static readonly string[] HandlerInterfaces = ["ICommandHandler", "IQueryHandler"];

    public List<Type> Commands { get; } = [];

    public List<Type> Queries { get; } = [];

    public List<(Type Handler, Type Result)> QueryResults { get; } = [];

    public List<Type> Decorators { get; } = [];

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
            var isDecorator = IsDecorator(t);
            if (isDecorator)
            {
                h.Decorators.Add(t);
            }

            if (!t.IsGenericTypeDefinition && !isDecorator)
            {
                // Слухач — пара «клас-обробник, подія»: один клас може реагувати на кілька подій.
                h.EventHandlers.AddRange(Names.InterfacesNamed(t, "IDomainEventHandler")
                    .Select(i => $"{t.Name}<{string.Join(", ", i.GetGenericArguments().Select(a => a.Name))}>"));
            }

            if (isDecorator || t.IsGenericTypeDefinition)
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

    private static bool IsDecorator(Type t)
    {
        var own = HandlerInterfaces.SelectMany(n => Names.InterfacesNamed(t, n)).Select(Names.Bare).ToHashSet();
        if (own.Count == 0)
        {
            return false;
        }

        return t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .SelectMany(c => c.GetParameters())
            .Any(p => p.ParameterType.IsInterface && own.Contains(Names.Bare(p.ParameterType)));
    }
}
