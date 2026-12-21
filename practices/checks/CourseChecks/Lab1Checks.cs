namespace CourseChecks;

/// <summary>ЛР1 «Дослідження предметної області» (FRAME §5, §6).</summary>
[UpTo(1)]
public sealed class Lab1Checks
{
    private const string Where = "інструкція ЛР1";

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Кореневі_файли_репозиторію()
    {
        var p = Repo.Product;
        var required = new[] { "global.json", "Directory.Build.props", "Directory.Packages.props", "README.md", $"{p}.slnx" };
        Fail.IfAny(
            required.Where(f => !File.Exists(Repo.PathOf(f))).Select(f => $"{f} — файлу немає в корені репозиторію"),
            $"ЛР1: бракує кореневих файлів (FRAME §3, {Where}, структура репозиторію):");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Документи_дизайну_01_06_і_09()
    {
        string[] files =
        [
            "docs/design/01-vision.md", "docs/design/02-event-storming.md", "docs/design/03-subdomains.md",
            "docs/design/04-context-map.md", "docs/design/05-bounded-context-canvases.md", "docs/design/06-glossary.md",
            "docs/design/09-rules.md",
        ];
        Fail.IfAny(Docs.MissingOrEmpty(files), $"ЛР1: бракує документів дизайну або вони порожні ({Where}, частини 1 і 2):");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Каталог_правил_09_rules()
    {
        var text = Docs.Read("docs", "design", "09-rules.md");
        Fail.Unless(text is not null, $"ЛР1: немає docs/design/09-rules.md — каталогу правил BR-xx, інваріантів I-x і політик P-x ({Where}, частина 1).");
        const string look = "docs/design/09-rules.md: кожне правило має власний номер (BR-01, I-1, P-1), див. " + Where + ", завдання про каталог правил.";
        Fail.IfBelow(Docs.DistinctIds(text!, "BR"), "Lab1.BusinessRules", "різних бізнес-правил BR-xx", look);
        Fail.IfBelow(Docs.DistinctIds(text!, "I"), "Lab1.Invariants", "різних інваріантів I-x", look);
        Fail.IfBelow(Docs.DistinctIds(text!, "P"), "Lab1.Policies", "різних політик P-x", look);
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Глосарій_єдиної_мови()
    {
        var text = Docs.Read("docs", "design", "06-glossary.md");
        Fail.Unless(text is not null, $"ЛР1: немає docs/design/06-glossary.md ({Where}, єдина мова).");
        Fail.IfBelow(Docs.GlossaryTerms(text!), "Lab1.GlossaryTerms", "термінів у глосарії (рядків таблиці, заголовків ### або пунктів «- **Термін**»)",
            $"docs/design/06-glossary.md; кожен термін — з означенням і прикладом ({Where}).");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Канваси_обмежених_контекстів()
    {
        var text = Docs.Read("docs", "design", "05-bounded-context-canvases.md");
        Fail.Unless(text is not null, $"ЛР1: немає docs/design/05-bounded-context-canvases.md ({Where}, частина 2).");
        Fail.IfBelow(Docs.Headings(text!, 2), "Lab1.ContextCanvases", "канвасів контекстів (заголовків «## Назва контексту»)",
            $"docs/design/05-bounded-context-canvases.md: один розділ ## на кожен контекст ({Where}).");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_ADR()
    {
        var adr = Docs.AdrFiles();
        Fail.IfBelow(adr.Count, "Lab1.Adr", "рішень ADR у docs/adr (файли 0001-назва.md)",
            $"docs/adr/0001-*.md — перше архітектурне рішення ({Where}, частина 2; FRAME §3).", adr);
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Рисунки_в_docs_figures()
    {
        var figures = Repo.PathOf("docs", "figures");
        var count = Directory.Exists(figures) ? Directory.EnumerateFiles(figures, "*", SearchOption.AllDirectories).Count() : 0;
        Fail.Unless(count > 0,
            $"ЛР1: тека docs/figures порожня або її немає. Покладіть туди діаграми (PlantUML або експорт PNG/SVG): карту контекстів, Event Storming ({Where}).");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Проєкт_Domain_без_залежностей()
    {
        Repo.Require("Domain", 1);
        var csproj = Repo.CsprojOf("Domain");
        var refs = Repo.ProjectReferences(csproj);
        Fail.IfAny(refs.Select(r => $"{Repo.Relative(csproj)} посилається на {r}"),
            "ЛР1: доменний проєкт не може посилатися на інші проєкти (FRAME §3; правило залежностей, лекція 3):");
        var packages = Repo.PackageReferences(csproj)
            .Where(p => p.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase) ||
                        p.StartsWith("Microsoft.Maui", StringComparison.OrdinalIgnoreCase) ||
                        p.StartsWith("CommunityToolkit", StringComparison.OrdinalIgnoreCase) ||
                        p.Contains("Sqlite", StringComparison.OrdinalIgnoreCase));
        Fail.IfAny(packages.Select(p => $"{Repo.Relative(csproj)}: пакет {p}"),
            "ЛР1: доменний проєкт не може залежати від пакетів бази даних чи інтерфейсу:");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Щонайменше_два_контексти_у_Domain()
    {
        var model = DomainModel.Load(1);
        var contexts = model.Contexts(Repo.Product);
        Fail.IfBelow(contexts.Count, "Lab1.Contexts", $"просторів імен контекстів {Repo.Product}.Domain.<Контекст> (без SharedKernel та Integration)",
            $"src/{Repo.Product}.Domain: кожен обмежений контекст — окремий простір імен ({Where}, частина 2; FRAME §3).", contexts);
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Контексти_ізольовані_один_від_одного()
    {
        var model = DomainModel.Load(1);
        var p = Repo.Product;
        var contexts = model.Contexts(p);
        var problems = new List<string>();
        foreach (var source in contexts)
        {
            var sourceNs = $"{p}.Domain.{source}";
            var forbidden = contexts.Where(c => c != source).Select(c => $"{p}.Domain.{c}");
            problems.AddRange(Arch.Violations(model.Assembly, forbidden, t => IsInContext(t, sourceNs)));
        }

        Fail.IfAny(problems,
            $"ЛР1: контексти мають бути ізольовані: {p}.Domain.<A> не посилається на {p}.Domain.<B>. Дозволено лише SharedKernel і явний шар " +
            $"з Integration/AntiCorruption/Acl у назві простору імен ({Where}, перекладач між контекстами; FRAME §4). Порушення:");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Модульні_тести_Domain_і_тест_ізоляції()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Domain.Tests"),
            $"ЛР1: немає проєкту tests/{p}.Domain.Tests/{p}.Domain.Tests.csproj: для ЛР1 він обов'язковий (FRAME §3).");
        var count = Repo.CountTests("Domain.Tests");
        Fail.IfBelow(count, "Lab1.DomainTests", $"тестів ([Fact]/[Theory]) у tests/{p}.Domain.Tests", $"{Where}, частина 2: перші модульні тести моделі.");

        var testsRoot = Repo.PathOf("tests");
        var hasIsolationTest = Repo.CsFiles(testsRoot).Any(f =>
        {
            var code = Repo.CodeWithoutComments(f);
            return code.Contains("HaveDependencyOn", StringComparison.Ordinal) ||
                   code.Contains("Isolation", StringComparison.OrdinalIgnoreCase) ||
                   code.Contains("ізоляц", StringComparison.OrdinalIgnoreCase) ||
                   code.Contains("Ізоляц", StringComparison.Ordinal);
        });
        Fail.Unless(hasIsolationTest,
            $"ЛР1: у tests/ не знайдено тесту ізоляції контекстів (очікується NetArchTest HaveDependencyOn або тест, у назві якого є Isolation/Ізоляція). " +
            $"Він має перевіряти обидва напрямки: A не знає B і B не знає A ({Where}, частина 2).");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Консольний_показ_моделі_demo()
    {
        var p = Repo.Product;
        var csproj = Repo.PathOf("demo", $"{p}.Demo", $"{p}.Demo.csproj");
        Fail.Unless(File.Exists(csproj),
            $"ЛР1: немає консольного показу моделі demo/{p}.Demo/{p}.Demo.csproj (FRAME §3; {Where}, частина 2).");
    }

    [Fact]
    [Trait("Lab", "1")]
    public void ЛР1_Звіт() => Docs.RequireReport(1);

    internal static bool IsInContext(Type t, string contextNamespace)
    {
        var ns = t.Namespace ?? string.Empty;
        if (!(ns == contextNamespace || ns.StartsWith(contextNamespace + ".", StringComparison.Ordinal)))
        {
            return false;
        }

        // Явний шар інтеграції всередині контексту (…Scheduling.Integration) може знати про інший контекст.
        return !ns[contextNamespace.Length..].Split('.', StringSplitOptions.RemoveEmptyEntries).Any(DomainModel.IsSharedOrIntegration);
    }
}
