using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР7 «Мобільний застосунок»: MVVM без MAUI у ViewModels, екрани, тести (FRAME §4, §6).</summary>
[UpTo(7)]
public sealed class Lab7Checks
{
    private const string Where = "інструкція ЛР7";

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Presentation_не_знає_Microsoft_Maui()
    {
        var p = Repo.Product;
        var presentation = Repo.Require("Presentation", 7);
        var problems = new List<string>();
        problems.AddRange(Repo.PackageReferences(Repo.CsprojOf("Presentation"))
            .Where(pkg => pkg.StartsWith("Microsoft.Maui", StringComparison.OrdinalIgnoreCase) || pkg.StartsWith("CommunityToolkit.Maui", StringComparison.OrdinalIgnoreCase))
            .Select(pkg => $"src/{p}.Presentation/{p}.Presentation.csproj: пакет {pkg}"));
        var csprojText = File.ReadAllText(Repo.CsprojOf("Presentation"));
        if (Regex.IsMatch(csprojText, @"<UseMaui>\s*true\s*</UseMaui>", RegexOptions.IgnoreCase))
        {
            problems.Add($"src/{p}.Presentation/{p}.Presentation.csproj: <UseMaui>true</UseMaui>");
        }

        problems.AddRange(Arch.ReferencedAssemblies(presentation, "Microsoft.Maui", "CommunityToolkit.Maui").Select(a => $"збірка посилається на {a}"));
        problems.AddRange(Arch.Violations(presentation, ["Microsoft.Maui", "CommunityToolkit.Maui"]));
        Fail.IfAny(problems,
            $"ЛР7: ViewModels і решта Presentation не посилаються на Microsoft.Maui — так вони тестуються на будь-якій ОС (FRAME §4; {Where}). Порушення:");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_ViewModels_нащадки_ObservableObject()
    {
        var p = Repo.Product;
        var presentation = Repo.Require("Presentation", 7);
        Fail.Unless(Repo.PackageReferences(Repo.CsprojOf("Presentation")).Any(pkg => pkg.Equals("CommunityToolkit.Mvvm", StringComparison.OrdinalIgnoreCase)),
            $"ЛР7: src/{p}.Presentation має посилатися на пакет CommunityToolkit.Mvvm (FRAME §2, §4.1).");

        var viewModels = Repo.TypesOf(presentation)
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("ViewModel", StringComparison.Ordinal))
            .ToList();
        var observable = viewModels.Where(t => Names.DerivesFrom(t, "ObservableObject")).ToList();

        // Незмінний рядок списку (лише get-властивості, без команд) може бути простим класом або record:
        // йому нема про що сповіщати інтерфейс. Усе, що має стан чи команди, — нащадок ObservableObject.
        var broken = viewModels.Except(observable).Where(HasStateOrCommands).Select(t => t.FullName ?? t.Name);
        Fail.IfAny(broken,
            $"ЛР7: ViewModel зі станом або командами має бути нащадком ObservableObject з CommunityToolkit.Mvvm, інакше екран не дізнається про зміни (FRAME §4.1; {Where}). Не успадковують:");
        Fail.IfBelow(observable.Count, "Lab7.ViewModels", $"ViewModels екранів (нащадків ObservableObject) у src/{p}.Presentation",
            $"{Where}, частина 1.", observable.Select(t => t.Name));
    }

    private static bool HasStateOrCommands(Type t)
    {
        var properties = t.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        var hasSetter = properties.Any(pr => pr.SetMethod is { IsPublic: true } setter &&
                                             !setter.ReturnParameter.GetRequiredCustomModifiers().Any(m => m.Name == "IsExternalInit"));
        var hasCommand = properties.Any(pr => pr.PropertyType.Name.EndsWith("Command", StringComparison.Ordinal) ||
                                              pr.PropertyType.GetInterfaces().Any(i => i.Name == "ICommand"));
        return hasSetter || hasCommand;
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Екрани_MAUI()
    {
        var p = Repo.Product;
        var maui = Repo.SrcDir("Maui");
        Fail.Unless(Repo.HasSrc("Maui"), $"Немає проєкту src/{p}.Maui/{p}.Maui.csproj: для ЛР7 він обов'язковий.");
        var pages = Directory.EnumerateFiles(maui, "*.xaml", SearchOption.AllDirectories)
            .Where(f => !Repo.IsBuildOutput(f))
            .Where(f =>
            {
                var name = Path.GetFileName(f);
                if (name is "App.xaml" or "AppShell.xaml")
                {
                    return false;
                }

                return name.EndsWith("Page.xaml", StringComparison.Ordinal) || File.ReadAllText(f).Contains("<ContentPage", StringComparison.Ordinal);
            })
            .Select(Path.GetFileNameWithoutExtension)
            .ToList();
        Fail.IfBelow(pages.Count, "Lab7.Screens", $"екранів (*Page.xaml або ContentPage) у src/{p}.Maui",
            $"{Where}: список, деталі, форма створення, форма зміни/дії, налаштування/довідка.", pages!);
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Навігація_через_порт_і_карта_екранів()
    {
        var p = Repo.Product;
        Repo.Require("Presentation", 7);
        var shell = Repo.CsFiles(Repo.SrcDir("Presentation"))
            .Where(f => Regex.IsMatch(Repo.CodeWithoutComments(f), @"\bShell\s*\.\s*Current\b|\bRouting\s*\.\s*RegisterRoute\b"))
            .Select(Repo.Relative);
        Fail.IfAny(shell,
            $"ЛР7: ViewModels переходять між екранами через власний порт навігації (інтерфейс у Presentation, реалізація в {p}.Maui), а не через Shell.Current ({Where}, частина 2). Знайдено в:");
        Fail.IfAny(Docs.MissingOrEmpty(["docs/design/10-screens.md"]),
            $"ЛР7: потрібна карта екранів docs/design/10-screens.md ({Where}, завдання 1.1):");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Тести_Presentation()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Presentation.Tests"), $"ЛР7: немає проєкту tests/{p}.Presentation.Tests/{p}.Presentation.Tests.csproj (FRAME §3).");
        Fail.IfBelow(Repo.CountTests("Presentation.Tests"), "Lab7.PresentationTests", $"тестів ViewModel у tests/{p}.Presentation.Tests",
            $"{Where}, частина 2: стани екрана, команди, помилки полів.");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Знімки_екранів()
    {
        string[] imageExt = [".png", ".jpg", ".jpeg", ".webp"];
        // Місце знімків за інструкцією ЛР7 — docs/labs/lab-07/; docs/screenshots/ теж приймається.
        var images = new[] { Repo.PathOf("docs", "labs", "lab-07"), Repo.PathOf("docs", "screenshots") }
            .Where(Directory.Exists)
            .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories));
        var list = images.Where(f => imageExt.Contains(Path.GetExtension(f).ToLowerInvariant())).Select(Repo.Relative).ToList();
        Fail.IfBelow(list.Count, "Lab7.Screenshots", "знімків екрана з емулятора (PNG/JPG у docs/labs/lab-07/)",
            $"docs/labs/lab-07/ з іменами NN-екран-стан-тема.png ({Where}, завдання 2.7); посилання на знімки — у звіті lab-07.md.", list);
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Звіт() => Docs.RequireReport(7);
}
