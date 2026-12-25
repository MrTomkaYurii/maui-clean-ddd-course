using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР5 «Верстка»: екрани, токени, власні компоненти, знімки.</summary>
[UpTo(5)]
public sealed class Lab5Checks
{
    private const string Where = "інструкція ЛР5";

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Екрани_MAUI()
    {
        var p = Repo.Product;
        RequireMaui();
        var pages = Pages().Select(Path.GetFileNameWithoutExtension).ToList();
        Fail.IfBelow(pages.Count, "Lab5.Screens", $"екранів (*Page.xaml або ContentPage) у src/{p}.Maui",
            $"{Where}: список, деталі, форма створення, форма зміни/дії, налаштування/довідка.", pages!);
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Карта_екранів()
    {
        Fail.IfAny(Docs.MissingOrEmpty(["docs/design/10-screens.md"]),
            $"ЛР5: потрібна карта екранів docs/design/10-screens.md ({Where}):");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Сторінка_не_називає_кольорів()
    {
        RequireMaui();
        // Колір, записаний у розмітці сторінки, не змінюється разом із темою. Transparent кольором не вважається.
        var literal = new Regex(@"\b\w*(?:Color|Background|Stroke|Fill)\s*=\s*""(?!Transparent"")(#[0-9A-Fa-f]{3,8}|[A-Z][A-Za-z]+)""");
        var problems = Pages()
            .SelectMany(f => literal.Matches(Regex.Replace(File.ReadAllText(f), "<!--.*?-->", "", RegexOptions.Singleline))
                .Select(m => $"{Repo.Relative(f)}: {m.Value}"));
        Fail.IfAny(problems,
            $"ЛР5: сторінка називає стиль, а не колір; кольори живуть у Resources/Styles ({Where}, завдання 1.3). Знайдено:");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Прив_язки_мають_тип()
    {
        RequireMaui();
        var problems = Pages()
            .Where(f => File.ReadAllText(f) is var xaml && xaml.Contains("{Binding", StringComparison.Ordinal) && !xaml.Contains("x:DataType", StringComparison.Ordinal))
            .Select(Repo.Relative);
        Fail.IfAny(problems,
            $"ЛР5: сторінка з прив'язками має x:DataType, інакше помилка в назві властивості дасть порожнє місце, а не помилку збирання ({Where}):");
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Власні_компоненти()
    {
        RequireMaui();
        // Проєкт MAUI тут не збирається, тож компонент шукаємо в тексті: нащадок елемента MAUI з прив'язуваною властивістю.
        var components = Repo.CsFiles(Repo.SrcDir("Maui"))
            .Select(f => (Path: f, Code: Repo.CodeWithoutComments(f)))
            .Where(f => f.Code.Contains("BindableProperty.Create", StringComparison.Ordinal) && Regex.IsMatch(f.Code, @"\bclass\s+\w+"))
            .Select(f => Path.GetFileName(f.Path))
            .ToList();
        Fail.IfBelow(components.Count, "Lab5.Components", $"власних компонентів із прив'язуваними властивостями (BindableProperty.Create) у src/{Repo.Product}.Maui",
            $"{Where}: поле форми, панель станів, компонент вашої теми.", components);
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Знімки_екранів()
    {
        string[] imageExt = [".png", ".jpg", ".jpeg", ".webp"];
        // Місце знімків за інструкцією ЛР5 — docs/labs/lab-05/; docs/screenshots/ теж приймається.
        var images = new[] { Repo.PathOf("docs", "labs", "lab-05"), Repo.PathOf("docs", "screenshots") }
            .Where(Directory.Exists)
            .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories));
        var list = images.Where(f => imageExt.Contains(Path.GetExtension(f).ToLowerInvariant())).Select(Repo.Relative).ToList();
        Fail.IfBelow(list.Count, "Lab5.Screenshots", "знімків екрана з емулятора (PNG/JPG у docs/labs/lab-05/)",
            $"docs/labs/lab-05/ з іменами NN-екран-стан-тема.png ({Where}); посилання на знімки — у звіті lab-05.md.", list);
    }

    [Fact]
    [Trait("Lab", "5")]
    public void ЛР5_Звіт() => Docs.RequireReport(5);

    private static void RequireMaui() =>
        Fail.Unless(Repo.HasSrc("Maui"), $"Немає проєкту src/{Repo.Product}.Maui/{Repo.Product}.Maui.csproj: для ЛР5 він обов'язковий.");

    private static List<string> Pages() =>
        Directory.EnumerateFiles(Repo.SrcDir("Maui"), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !Repo.IsBuildOutput(f) && Path.GetFileName(f) is not ("App.xaml" or "AppShell.xaml"))
            .Where(f => f.EndsWith("Page.xaml", StringComparison.Ordinal) || File.ReadAllText(f).Contains("<ContentPage", StringComparison.Ordinal))
            .ToList();
}
