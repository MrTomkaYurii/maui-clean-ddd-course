using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР6 «MVVM»: ViewModels без MAUI, навігація через порт, тести.</summary>
[UpTo(6)]
public sealed class Lab6Checks
{
    private const string Where = "інструкція ЛР6";

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Presentation_не_знає_Microsoft_Maui()
    {
        var p = Repo.Product;
        var presentation = Repo.Require("Presentation", 6);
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
            $"ЛР6: ViewModels і решта Presentation не посилаються на Microsoft.Maui — так вони тестуються на будь-якій ОС ({Where}). Порушення:");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Посилання_Presentation_і_Maui()
    {
        var p = Repo.Product;
        Repo.Require("Presentation", 6);
        Fail.Unless(Repo.HasSrc("Maui"), $"Немає проєкту src/{p}.Maui/{p}.Maui.csproj: для ЛР6 він обов'язковий.");
        var presentation = Repo.ProjectReferences(Repo.CsprojOf("Presentation"));
        var maui = Repo.ProjectReferences(Repo.CsprojOf("Maui"));
        var problems = presentation.Where(r => r != $"{p}.Application").Select(r => $"{p}.Presentation → {r}: заборонене посилання (дозволено лише {p}.Application)")
            .Concat(new[] { $"{p}.Presentation", $"{p}.Infrastructure" }.Except(maui, StringComparer.Ordinal).Select(r => $"{p}.Maui → {r}: бракує обов'язкового посилання"))
            .Concat(maui.Except([$"{p}.Presentation", $"{p}.Infrastructure", $"{p}.Client"], StringComparer.Ordinal).Select(r => $"{p}.Maui → {r}: зайве посилання"))
            .ToList();
        if (!presentation.Contains($"{p}.Application"))
        {
            problems.Add($"{p}.Presentation → {p}.Application: бракує обов'язкового посилання");
        }

        problems.AddRange(Arch.Violations(Repo.Require("Presentation", 6), [$"{p}.Infrastructure", "Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite"]));
        Fail.IfAny(problems, $"ЛР6: екрани знають лише сценарії, а MAUI є коренем композиції ({Where}). Порушення:");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_ViewModels_нащадки_ObservableObject()
    {
        var p = Repo.Product;
        var presentation = Repo.Require("Presentation", 6);
        Fail.Unless(Repo.PackageReferences(Repo.CsprojOf("Presentation")).Any(pkg => pkg.Equals("CommunityToolkit.Mvvm", StringComparison.OrdinalIgnoreCase)),
            $"ЛР6: src/{p}.Presentation має посилатися на пакет CommunityToolkit.Mvvm.");

        var viewModels = Repo.TypesOf(presentation)
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("ViewModel", StringComparison.Ordinal))
            .ToList();
        var observable = viewModels.Where(t => Names.DerivesFrom(t, "ObservableObject")).ToList();

        // Незмінний рядок списку (лише get-властивості, без команд) може бути простим класом або record:
        // йому нема про що сповіщати інтерфейс. Усе, що має стан чи команди, — нащадок ObservableObject.
        var broken = viewModels.Except(observable).Where(HasStateOrCommands).Select(t => t.FullName ?? t.Name);
        Fail.IfAny(broken,
            $"ЛР6: ViewModel зі станом або командами має бути нащадком ObservableObject з CommunityToolkit.Mvvm, інакше екран не дізнається про зміни ({Where}). Не успадковують:");
        Fail.IfBelow(observable.Count, "Lab6.ViewModels", $"ViewModels екранів (нащадків ObservableObject) у src/{p}.Presentation",
            $"{Where}.", observable.Select(t => t.Name));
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
    [Trait("Lab", "6")]
    public void ЛР6_Навігація_через_порт()
    {
        var p = Repo.Product;
        Repo.Require("Presentation", 6);
        var shell = Repo.CsFiles(Repo.SrcDir("Presentation"))
            .Where(f => Regex.IsMatch(Repo.CodeWithoutComments(f), @"\bShell\s*\.\s*Current\b|\bRouting\s*\.\s*RegisterRoute\b"))
            .Select(Repo.Relative);
        Fail.IfAny(shell,
            $"ЛР6: ViewModels переходять між екранами через власний порт навігації (інтерфейс у Presentation, реалізація в {p}.Maui), а не через Shell.Current ({Where}). Знайдено в:");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Тести_Presentation()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Presentation.Tests"), $"ЛР6: немає проєкту tests/{p}.Presentation.Tests/{p}.Presentation.Tests.csproj.");
        Fail.IfBelow(Repo.CountTests("Presentation.Tests"), "Lab6.PresentationTests", $"тестів ViewModel у tests/{p}.Presentation.Tests",
            $"{Where}: стани екрана, команди, помилки полів.");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Вигаданих_даних_немає()
    {
        var sample = Path.Combine(Repo.SrcDir("Maui"), "Sample");
        Fail.IfAny(Directory.Exists(sample) ? Repo.CsFiles(sample).Select(Repo.Relative) : [],
            $"ЛР6: екрани показують дані сценаріїв, тож вигадані дані з ЛР5 мають зникнути ({Where}, завдання 2.2). Лишилися:");
    }

    [Fact]
    [Trait("Lab", "6")]
    public void ЛР6_Звіт() => Docs.RequireReport(6);
}
