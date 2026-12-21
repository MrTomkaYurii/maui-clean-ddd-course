using System.Globalization;
using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР8 «Випуск і зміна вимог»: конвеєр із покриттям і релізом, міграція з даними (FRAME §4, §6).</summary>
[UpTo(8)]
public sealed class Lab8Checks
{
    private const string Where = "інструкція ЛР8";

    [Fact]
    [Trait("Lab", "8")]
    public void ЛР8_Конвеєр_покриття_з_порогом()
    {
        var text = Repo.WorkflowText();
        Fail.Unless(text.Length > 0, $"ЛР8: немає файлу конвеєра .github/workflows/ci.yml ({Where}).");
        Fail.Unless(Regex.IsMatch(text, "coverage|покриття", RegexOptions.IgnoreCase),
            $"ЛР8: у конвеєрі немає кроку покриття коду (напр. dotnet test … --coverage) (FRAME §4; {Where}, частина 1).");

        var min = Thresholds.Get("Lab8.CoverageThreshold");
        var hasGate = text.Split('\n')
            .Where(l => Regex.IsMatch(l, "coverage|покриття|threshold|gate", RegexOptions.IgnoreCase))
            .SelectMany(l => Regex.Matches(l, @"(?<![\w.])(\d{2,3})(?![\w.])").Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)))
            .Any(n => n >= min && n <= 100);
        Fail.Unless(hasGate,
            $"ЛР8: конвеєр має падати, якщо покриття Domain і Application нижче {min}% рядків (поріг Lab8.CoverageThreshold). " +
            $"Не знайдено рядка з coverage/threshold/gate і числом від {min} до 100 у .github/workflows ({Where}, частина 1).");
    }

    [Fact]
    [Trait("Lab", "8")]
    public void ЛР8_Конвеєр_релізна_збірка_і_артефакт()
    {
        var text = Repo.WorkflowText();
        var problems = new List<string>();
        if (!Regex.IsMatch(text, @"dotnet\s+publish|-c\s+Release|--configuration\s+Release", RegexOptions.IgnoreCase))
        {
            problems.Add("немає кроку релізної збірки (dotnet publish … -c Release)");
        }

        if (!text.Contains("upload-artifact", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add("релізний APK/AAB не викладається як артефакт (actions/upload-artifact)");
        }

        if (!text.Contains("run_number", StringComparison.Ordinal))
        {
            problems.Add("versionCode не береться з номера запуску (очікується -p:ApplicationVersion=${{ github.run_number }})");
        }

        Fail.IfAny(problems, $"ЛР8: у .github/workflows (FRAME §4; {Where}, частина 1):");
    }

    [Fact]
    [Trait("Lab", "8")]
    public void ЛР8_Версія_застосунку_в_Maui_csproj()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasSrc("Maui"), $"Немає проєкту src/{p}.Maui/{p}.Maui.csproj: для ЛР8 він обов'язковий.");
        var text = File.ReadAllText(Repo.CsprojOf("Maui"));
        var problems = new List<string>();
        if (!text.Contains("<ApplicationDisplayVersion>", StringComparison.Ordinal))
        {
            problems.Add("немає ApplicationDisplayVersion (номер версії для людей, напр. 1.0)");
        }

        if (!text.Contains("<ApplicationVersion", StringComparison.Ordinal))
        {
            problems.Add("немає ApplicationVersion (versionCode, ціле число, що лише зростає)");
        }

        if (!text.Contains("<ApplicationId>", StringComparison.Ordinal))
        {
            problems.Add("немає ApplicationId");
        }

        Fail.IfAny(problems, $"ЛР8: src/{p}.Maui/{p}.Maui.csproj ({Where}, частина 1, номер версії):");
    }

    [Fact]
    [Trait("Lab", "8")]
    public void ЛР8_Зміна_вимог_зачіпає_базу_і_є_тест_оновлення()
    {
        var p = Repo.Product;
        Repo.Require("Infrastructure", 8);
        var migrations = Lab6Checks.Migrations();
        Fail.IfBelow(migrations.Count, "Lab8.Migrations", "міграцій (перша з ЛР6 + міграція зміни вимог версії 1.1)",
            $"{Where}, частина 2: зміна моделі і міграція з даними.", migrations);

        var upgradeTests = Repo.CsFiles(Repo.TestsDir("Infrastructure.Tests"))
            .Where(f => Regex.IsMatch(Path.GetFileName(f), "Upgrade|Migration|Оновлен", RegexOptions.IgnoreCase) ||
                        Regex.IsMatch(Repo.CodeWithoutComments(f), @"void\s+\w*(Upgrade|Оновлен|Migrat)\w*\s*\(|Task\s+\w*(Upgrade|Оновлен|Migrat)\w*\s*\(", RegexOptions.IgnoreCase))
            .Select(Repo.Relative)
            .ToList();
        Fail.IfBelow(upgradeTests.Count, "Lab8.UpgradeTests",
            $"файлів із тестом оновлення бази попередньої версії у tests/{p}.Infrastructure.Tests (у назві файлу або методу Upgrade/Migration/Оновлення)",
            $"{Where}, частина 2: тест відкриває базу версії 1.0, застосовує міграції і перевіряє, що дані збереглися.", upgradeTests);
    }

    [Fact]
    [Trait("Lab", "8")]
    public void ЛР8_Документи_випуску_і_зміни_вимог()
    {
        string[] files =
        [
            "docs/release/trim-warnings.md", "docs/release/privacy.md", "docs/release/checklist.md",
            "docs/design/11-change-request.md", "docs/design/11-change-impact.md",
        ];
        Fail.IfAny(Docs.MissingOrEmpty(files, 150), $"ЛР8: бракує документів випуску або зміни вимог ({Where}, частини 1 і 2):");
    }

    [Fact]
    [Trait("Lab", "8")]
    public void ЛР8_Попередження_trimming_не_сховані()
    {
        var files = Directory.EnumerateFiles(Repo.Root, "*.csproj", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Repo.Root, "Directory.Build.*", SearchOption.AllDirectories))
            .Where(f => !Repo.IsBuildOutput(f) && !Repo.Relative(f).StartsWith("checks/", StringComparison.Ordinal));
        var hidden = files
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"<NoWarn>[^<]*\bIL[23]\d{3}", RegexOptions.IgnoreCase))
            .Select(Repo.Relative);
        Fail.IfAny(hidden,
            $"ЛР8: попередження trimming (IL2xxx/IL3xxx) не можна ховати через NoWarn — їх виправляють або описують у docs/release/trim-warnings.md ({Where}, KPI 6). Файли:");
    }

    [Fact]
    [Trait("Lab", "8")]
    public void ЛР8_Звіт() => Docs.RequireReport(8);
}
