using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CourseChecks.Support;

/// <summary>
/// Репозиторій студента: корінь, назва продукту, шляхи до проєктів і документів,
/// завантажені збірки шарів. Усе знаходиться за конвенціями FRAME §3 і §4.1, а не за назвою теми.
/// </summary>
public static class Repo
{
    private static readonly Lazy<string?> LazyRoot = new(FindRoot);
    private static readonly Lazy<(string? Product, string? Problem)> LazyProduct = new(FindProduct);
    private static readonly Dictionary<string, Assembly?> Loaded = new(StringComparer.Ordinal);

    public static readonly string[] SourceLayers = ["Domain", "Application", "Infrastructure", "Presentation", "Maui"];
    public static readonly string[] TestProjects = ["Domain.Tests", "Application.Tests", "Infrastructure.Tests", "Presentation.Tests", "ArchitectureTests"];

    /// <summary>Корінь репозиторію; якщо його не знайдено, тест падає з поясненням.</summary>
    public static string Root =>
        LazyRoot.Value ?? throw Fail.Now(
            "Не вдалося знайти корінь репозиторію: тека, де є src/ і файл *.slnx або global.json. " +
            "Запускайте перевірку з кореня репозиторію (dotnet run --project checks/CourseChecks) " +
            "або задайте змінну середовища CHECK_ROOT. Див. FRAME §3 і README перевірки.");

    /// <summary>Назва продукту — префікс перед .Domain у назві теки src/*.Domain.</summary>
    public static string Product =>
        LazyProduct.Value.Product ?? throw Fail.Now(LazyProduct.Value.Problem!);

    public static string PathOf(params string[] parts) => Path.Combine([Root, .. parts]);

    public static string SrcDir(string layer) => PathOf("src", $"{Product}.{layer}");

    public static string TestsDir(string project) => PathOf("tests", $"{Product}.{project}");

    public static bool HasSrc(string layer) => File.Exists(Path.Combine(SrcDir(layer), $"{Product}.{layer}.csproj"));

    public static bool HasTests(string project) => File.Exists(Path.Combine(TestsDir(project), $"{Product}.{project}.csproj"));

    /// <summary>
    /// Збірка шару (наприклад, Domain). Якщо проєкту ще немає, тест падає з повідомленням,
    /// для якої лаби він обов'язковий. Тести попередніх лаб цей метод не викликають, тож не ламаються.
    /// </summary>
    public static Assembly Require(string layer, int lab)
    {
        if (!HasSrc(layer))
        {
            throw Fail.Now(
                $"Немає проєкту src/{Product}.{layer}/{Product}.{layer}.csproj: для ЛР{lab} він обов'язковий. " +
                $"Структуру тек і назви проєктів див. у FRAME §3 та в інструкції ЛР{lab}.");
        }

        var assembly = TryLoad($"{Product}.{layer}");
        return assembly ?? throw Fail.Now(
            $"Проєкт src/{Product}.{layer} є, але його збірку не вдалося завантажити. Переконайтеся, що " +
            $"назва збірки (AssemblyName) збігається з назвою проєкту {Product}.{layer} і що проєкт збирається " +
            "(dotnet build). Перевірку потрібно запускати через dotnet run, щоб вона перезібрала ваші проєкти.");
    }

    public static Assembly? TryLoad(string assemblyName)
    {
        lock (Loaded)
        {
            if (Loaded.TryGetValue(assemblyName, out var cached))
            {
                return cached;
            }

            Assembly? result = null;
            try
            {
                result = Assembly.Load(new AssemblyName(assemblyName));
            }
            catch (Exception)
            {
                var file = Path.Combine(AppContext.BaseDirectory, assemblyName + ".dll");
                if (File.Exists(file))
                {
                    try
                    {
                        result = Assembly.LoadFrom(file);
                    }
                    catch (Exception)
                    {
                        result = null;
                    }
                }
            }

            Loaded[assemblyName] = result;
            return result;
        }
    }

    /// <summary>Типи збірки без згенерованих компілятором (назви з &lt;...&gt;).</summary>
    public static IReadOnlyList<Type> TypesOf(Assembly assembly)
    {
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.Where(t => t is not null).Select(t => t!).ToArray();
        }

        return types.Where(t => !t.Name.Contains('<', StringComparison.Ordinal) && !t.Name.StartsWith("__", StringComparison.Ordinal))
            .ToList();
    }

    // ---------- Файли ----------

    public static IEnumerable<string> CsFiles(string dir) =>
        Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories).Where(f => !IsBuildOutput(f))
            : [];

    public static bool IsBuildOutput(string path)
    {
        var p = path.Replace('\\', '/');
        return p.Contains("/bin/", StringComparison.Ordinal) || p.Contains("/obj/", StringComparison.Ordinal);
    }

    public static string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    /// <summary>Текст C#-файлу без коментарів (щоб закоментований [Fact] чи DateTime.Now не рахувався).</summary>
    public static string CodeWithoutComments(string file)
    {
        var text = File.ReadAllText(file);
        text = Regex.Replace(text, @"/\*.*?\*/", m => new string('\n', m.Value.Count(c => c == '\n')), RegexOptions.Singleline);
        text = Regex.Replace(text, @"//[^\n]*", " ");
        return text;
    }

    /// <summary>Кількість тестових методів ([Fact]/[Theory]) у тестовому проєкті tests/&lt;Product&gt;.&lt;project&gt;.</summary>
    public static int CountTests(string project) =>
        CsFiles(TestsDir(project)).Sum(f => Regex.Matches(CodeWithoutComments(f), @"\[\s*(?:Xunit\.)?(?:Fact|Theory)(?:Attribute)?\b[^\]]*\]|,\s*(?:Xunit\.)?(?:Fact|Theory)\b").Count);

    /// <summary>Назви посилань на проєкти (без шляху і розширення) з .csproj.</summary>
    public static IReadOnlyList<string> ProjectReferences(string csproj) =>
        ReadItems(csproj, "ProjectReference").Select(i => Path.GetFileNameWithoutExtension(i.Replace('\\', '/'))).ToList();

    public static IReadOnlyList<string> PackageReferences(string csproj) => ReadItems(csproj, "PackageReference");

    private static IReadOnlyList<string> ReadItems(string csproj, string item)
    {
        if (!File.Exists(csproj))
        {
            return [];
        }

        var doc = XDocument.Load(csproj);
        return doc.Descendants()
            .Where(e => e.Name.LocalName == item)
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .Where(s => s.Length > 0)
            .ToList();
    }

    public static string CsprojOf(string layer) => Path.Combine(SrcDir(layer), $"{Product}.{layer}.csproj");

    /// <summary>Текст усіх файлів конвеєра в .github/workflows (порожній, якщо їх немає).</summary>
    public static string WorkflowText()
    {
        var dir = PathOf(".github", "workflows");
        if (!Directory.Exists(dir))
        {
            return string.Empty;
        }

        return string.Join("\n", Directory.EnumerateFiles(dir)
            .Where(f => f.EndsWith(".yml", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase))
            .Select(File.ReadAllText));
    }

    // ---------- Пошук кореня і продукту ----------

    private static string? FindRoot()
    {
        var env = Environment.GetEnvironmentVariable("CHECK_ROOT");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env))
        {
            return Path.GetFullPath(env);
        }

        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (IsRoot(dir.FullName))
            {
                return dir.FullName;
            }
        }

        var embedded = typeof(Repo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "CheckRoot")?.Value;
        return !string.IsNullOrWhiteSpace(embedded) && IsRoot(embedded) ? Path.GetFullPath(embedded) : null;
    }

    private static bool IsRoot(string dir) =>
        Directory.Exists(Path.Combine(dir, "src")) &&
        (Directory.EnumerateFiles(dir, "*.slnx").Any() || File.Exists(Path.Combine(dir, "global.json")));

    private static (string?, string?) FindProduct()
    {
        var src = Path.Combine(Root, "src");
        var candidates = Directory.EnumerateDirectories(src, "*.Domain")
            .Select(Path.GetFileName)
            .Where(n => n is not null && n.EndsWith(".Domain", StringComparison.Ordinal) && n.Length > ".Domain".Length)
            .Select(n => n![..^".Domain".Length])
            .ToList();

        return candidates.Count switch
        {
            1 when Regex.IsMatch(candidates[0], "^[A-Z][A-Za-z0-9]*$") => (candidates[0], null),
            1 => (null, $"Назва продукту «{candidates[0]}» має бути латиницею в PascalCase без крапок і пробілів (FRAME §3), напр. VetClinic."),
            0 => (null, "Не знайдено теку src/<Product>.Domain. Назва продукту визначається за нею (FRAME §3): створіть src/<Product>.Domain/<Product>.Domain.csproj (ЛР1)."),
            _ => (null, $"Знайдено кілька тек src/*.Domain ({string.Join(", ", candidates)}). Має бути рівно одна: назва продукту однакова в усіх проєктах (FRAME §3)."),
        };
    }
}
