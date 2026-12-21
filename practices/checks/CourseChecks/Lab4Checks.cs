using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР4 «Каркас застосунку»: п'ять проєктів, правило залежностей, CI (FRAME §3–§6).</summary>
[UpTo(4)]
public sealed class Lab4Checks
{
    private const string Where = "інструкція ЛР4";

    private static readonly string[] Ef = ["Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite", "SQLitePCL"];
    private static readonly string[] Ui = ["Microsoft.Maui", "CommunityToolkit.Maui"];

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_П_ять_проєктів_у_src()
    {
        var p = Repo.Product;
        Fail.IfAny(
            Repo.SourceLayers.Where(l => !Repo.HasSrc(l)).Select(l => $"src/{p}.{l}/{p}.{l}.csproj — немає"),
            $"ЛР4: потрібні п'ять проєктів навколо Domain (FRAME §3; {Where}, частина 2):");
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
            ["Presentation"] = [$"{p}.Application"],
            ["Maui"] = [$"{p}.Presentation", $"{p}.Infrastructure"],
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
            $"ЛР4: посилання ProjectReference мають іти лише всередину: Domain ← Application ← Infrastructure/Presentation ← Maui " +
            $"(FRAME §4; лекція 3; {Where}, архітектурні тести). Порушення:");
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
            ("Presentation", [$"{p}.Infrastructure", $"{p}.Maui", .. Ef, .. Ui]),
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
            $"ЛР4: правило залежностей порушено (NetArchTest за іменами збірок; FRAME §4; {Where}). Тип → заборонений простір імен:");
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
        Fail.IfAny(problems, $"ЛР4: шар застосунку не залежить від бази даних і інтерфейсу (FRAME §4; {Where}):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Архітектурні_тести()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("ArchitectureTests"),
            $"ЛР4: немає проєкту tests/{p}.ArchitectureTests/{p}.ArchitectureTests.csproj ({Where}, частина 2).");
        Fail.IfBelow(Repo.CountTests("ArchitectureTests"), "Lab4.ArchitectureTests", $"архітектурних тестів у tests/{p}.ArchitectureTests",
            $"{Where}: NetArchTest для кожного шару + перевірка посилань у .csproj.");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Конвеєр_CI()
    {
        var text = Repo.WorkflowText();
        Fail.Unless(text.Length > 0,
            $"ЛР4: немає файлу конвеєра .github/workflows/ci.yml (FRAME §3; {Where}, частина 2).");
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
    public void ЛР4_Прототип_все_в_сторінці()
    {
        var dir = Repo.PathOf("prototype");
        var files = Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Where(f => !Repo.IsBuildOutput(f)).ToList()
            : [];
        Fail.Unless(files.Any(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)),
            $"ЛР4: тека prototype/ порожня або її немає. Частина 1 ЛР4 — навмисний прототип одного екрана «все в сторінці» у prototype/{Repo.Product}.Prototype (FRAME §3, §5; {Where}).");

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
            $"ЛР4: прототип навмисно ізольований: без ProjectReference і поза рішенням, щоб не зачепити правило залежностей ({Where}, завдання 1.1):");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Вимоги_до_якості()
    {
        Fail.IfAny(Docs.MissingOrEmpty(["docs/quality.md"], 150),
            $"ЛР4: потрібен docs/quality.md — таблиця сценаріїв атрибутів якості з мірою і способом перевірки ({Where}, частина 1):");
        Fail.Unless(Docs.FilledRows(Docs.Read("docs", "quality.md")!) >= 3,
            $"ЛР4: у docs/quality.md менше трьох заповнених рядків таблиці сценаріїв якості ({Where}, частина 1).");
    }

    [Fact]
    [Trait("Lab", "4")]
    public void ЛР4_Звіт() => Docs.RequireReport(4);
}
