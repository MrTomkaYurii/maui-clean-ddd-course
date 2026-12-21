using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР6 «Збереження в SQLite»: міграції, перетворювачі, outbox, конкуренція (FRAME §4, §6).</summary>
[UpTo(6)]
public sealed class Lab6Checks
{
    private const string Where = "інструкція ЛР6";

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Міграції_і_жодного_EnsureCreated()
    {
        Repo.Require("Infrastructure", 6);
        var migrations = Migrations();
        Fail.IfBelow(migrations.Count, "Lab6.Migrations", $"міграцій EF Core у теці Migrations проєкту src/{Repo.Product}.Infrastructure",
            $"{Where}, частина 1: dotnet ef migrations add … --project src/{Repo.Product}.Infrastructure.", migrations);

        var ensureCreated = Repo.CsFiles(Repo.PathOf("src"))
            .Where(f => Regex.IsMatch(Repo.CodeWithoutComments(f), @"\bEnsureCreated(Async)?\s*\("))
            .Select(Repo.Relative);
        Fail.IfAny(ensureCreated,
            $"ЛР6: поряд із міграціями не можна викликати EnsureCreated — така база не знає про міграції і не оновиться у версії 1.1. " +
            $"Застосовуйте Database.Migrate/MigrateAsync ({Where}; FRAME §4). Файли:");

        var migrateCall = Repo.CsFiles(Repo.PathOf("src")).Any(f => Regex.IsMatch(Repo.CodeWithoutComments(f), @"\.\s*Migrate(Async)?\s*\("));
        Fail.Unless(migrateCall,
            $"ЛР6: у src/ не знайдено виклику Database.Migrate()/MigrateAsync() — міграції мають застосовуватися на пристрої під час запуску ({Where}, частина 1).");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_DbContext_і_конфігурації_поза_доменом()
    {
        var p = Repo.Product;
        var infrastructure = Repo.Require("Infrastructure", 6);
        var types = Repo.TypesOf(infrastructure);
        var problems = new List<string>();
        if (!types.Any(t => Names.DerivesFrom(t, "DbContext")))
        {
            problems.Add($"у src/{p}.Infrastructure немає нащадка DbContext");
        }

        if (!types.Any(t => Names.Implements(t, "IEntityTypeConfiguration")))
        {
            problems.Add($"у src/{p}.Infrastructure немає жодної конфігурації IEntityTypeConfiguration<T>");
        }

        var domain = Repo.Require("Domain", 6);
        problems.AddRange(Arch.Violations(domain, ["Microsoft.EntityFrameworkCore", "System.ComponentModel.DataAnnotations"])
            .Select(v => $"Domain: {v} (атрибути відображення в домені заборонені)"));
        Fail.IfAny(problems, $"ЛР6: відображення моделі на таблиці описується конфігураціями в Infrastructure, без атрибутів у домені ({Where}, частина 1):");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Перетворювачі_для_строгих_ідентифікаторів()
    {
        var model = DomainModel.Load(6);
        var infrastructure = Repo.Require("Infrastructure", 6);
        var converterTargets = Repo.TypesOf(infrastructure)
            .Select(t => Names.FindBase(t, "ValueConverter"))
            .Where(b => b is { IsGenericType: true })
            .SelectMany(b => b!.GetGenericArguments())
            .ToHashSet();
        var source = string.Join("\n", Repo.CsFiles(Repo.SrcDir("Infrastructure"))
            .Where(f => !f.Replace('\\', '/').Contains("/Migrations/", StringComparison.Ordinal))
            .Select(Repo.CodeWithoutComments));

        var missing = model.StrongIds
            .Where(id => !converterTargets.Contains(id) && !Regex.IsMatch(source, $@"\b{Regex.Escape(id.Name)}\b"))
            .Select(id => $"{id.Name}: немає перетворювача ValueConverter<{id.Name}, …> і тип не згадано в конфігураціях")
            .ToList();
        Fail.IfAny(missing,
            $"ЛР6: кожен строгий ідентифікатор, що зберігається, потребує перетворювача (ValueConverter або HasConversion) ({Where}, частина 1). Не знайдено для:");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Репозиторії_реалізовані_в_Infrastructure()
    {
        var model = DomainModel.Load(6);
        var application = Repo.Require("Application", 6);
        var infrastructure = Repo.Require("Infrastructure", 6);
        var ports = Repo.TypesOf(application).Concat(model.Types)
            .Where(t => t.IsInterface && (Names.Bare(t).EndsWith("Repository", StringComparison.Ordinal) || t.Name == "IUnitOfWork"))
            .ToList();
        var implemented = Repo.TypesOf(infrastructure).Where(t => t.IsClass && !t.IsAbstract)
            .SelectMany(t => t.GetInterfaces()).Select(i => i.IsGenericType ? i.GetGenericTypeDefinition() : i).ToHashSet();
        Fail.IfAny(ports.Where(port => !implemented.Contains(port)).Select(port => $"{port.Name} — немає реалізації в src/{Repo.Product}.Infrastructure"),
            $"ЛР6: порти збереження з ЛР5 мають реалізацію на EF Core ({Where}, частина 1–2):");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Outbox_і_оптимістичне_блокування()
    {
        var infrastructure = Repo.Require("Infrastructure", 6);
        var source = string.Join("\n", Repo.CsFiles(Repo.SrcDir("Infrastructure")).Select(Repo.CodeWithoutComments));
        var problems = new List<string>();
        if (!Repo.TypesOf(infrastructure).Any(t => t.Name.Contains("Outbox", StringComparison.OrdinalIgnoreCase)))
        {
            problems.Add("немає типів outbox (назва містить Outbox): подія має зберігатися в тій самій транзакції, що й зміна");
        }

        if (!Regex.IsMatch(source, @"\b(IsConcurrencyToken|IsRowVersion|ConcurrencyCheck|Timestamp)\b"))
        {
            problems.Add("не знайдено маркера паралельних змін (IsConcurrencyToken/IsRowVersion) у конфігураціях");
        }

        if (!source.Contains("DbUpdateConcurrencyException", StringComparison.Ordinal))
        {
            problems.Add("не знайдено обробки DbUpdateConcurrencyException (конфлікт має перехоплюватися і перекладатися в зрозумілу помилку)");
        }

        Fail.IfAny(problems, $"ЛР6: у src/{Repo.Product}.Infrastructure ({Where}, частина 2):");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Тести_Infrastructure_на_справжньому_SQLite()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Infrastructure.Tests"), $"ЛР6: немає проєкту tests/{p}.Infrastructure.Tests/{p}.Infrastructure.Tests.csproj (FRAME §3).");
        Fail.IfBelow(Repo.CountTests("Infrastructure.Tests"), "Lab6.InfrastructureTests", $"тестів у tests/{p}.Infrastructure.Tests",
            $"{Where}, частина 2: контрактні тести репозиторіїв, outbox, конкуренція на SQLite.");
        var usesSqlite = Repo.CsFiles(Repo.TestsDir("Infrastructure.Tests"))
            .Any(f => Regex.IsMatch(File.ReadAllText(f), @":memory:|Mode\s*=\s*Memory", RegexOptions.IgnoreCase));
        var inMemoryProvider = Repo.CsFiles(Repo.PathOf("tests")).Where(f => File.ReadAllText(f).Contains("UseInMemoryDatabase", StringComparison.Ordinal)).Select(Repo.Relative)
            .Concat(Directory.EnumerateFiles(Repo.PathOf("tests"), "*.csproj", SearchOption.AllDirectories)
                .Where(f => Repo.PackageReferences(f).Any(pkg => pkg.Equals("Microsoft.EntityFrameworkCore.InMemory", StringComparison.OrdinalIgnoreCase)))
                .Select(Repo.Relative));
        Fail.IfAny(inMemoryProvider,
            $"ЛР6: провайдер EF Core InMemory не годиться для перевірки: він не знає SQL, обмежень і транзакцій. Використовуйте SQLite «DataSource=:memory:» ({Where}, KPI 13). Знайдено:");
        Fail.Unless(usesSqlite,
            $"ЛР6: тести Infrastructure мають працювати на справжньому SQLite з базою в пам'яті (рядок з'єднання «DataSource=:memory:»), а не на InMemory-провайдері ({Where}).");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Звіт() => Docs.RequireReport(6);

    internal static IReadOnlyList<string> Migrations()
    {
        var root = Repo.SrcDir("Infrastructure");
        if (!Directory.Exists(root))
        {
            return [];
        }

        return Directory.EnumerateDirectories(root, "Migrations", SearchOption.AllDirectories)
            .Where(d => !Repo.IsBuildOutput(d + "/"))
            .SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase) &&
                        !Path.GetFileName(f).Contains("ModelSnapshot", StringComparison.OrdinalIgnoreCase) &&
                        Regex.IsMatch(File.ReadAllText(f), @":\s*Migration\b"))
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();
    }
}
