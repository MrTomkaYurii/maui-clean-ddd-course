using System.Text.RegularExpressions;

namespace CourseChecks.Support;

/// <summary>Перевірки документів (Markdown) у docs/.</summary>
public static class Docs
{
    /// <summary>Мінімальна кількість значущих символів, щоб документ не вважався заготовкою.</summary>
    public const int MinMeaningfulChars = 300;

    public static string? Read(params string[] parts)
    {
        var path = Repo.PathOf(parts);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    public static int Meaningful(string text) => text.Count(c => !char.IsWhiteSpace(c) && c != '#' && c != '|' && c != '-');

    /// <summary>Перелік відсутніх або порожніх документів серед заданих (шляхи відносно кореня).</summary>
    public static IEnumerable<string> MissingOrEmpty(IEnumerable<string> relativePaths, int minChars = MinMeaningfulChars)
    {
        foreach (var rel in relativePaths)
        {
            var path = Repo.PathOf(rel.Split('/'));
            if (!File.Exists(path))
            {
                yield return $"{rel} — файлу немає";
            }
            else if (Meaningful(File.ReadAllText(path)) < minChars)
            {
                yield return $"{rel} — майже порожній (менше {minChars} значущих символів)";
            }
        }
    }

    /// <summary>Рядки даних у таблицях Markdown: рядки «| … |» після рядка-роздільника «|---|».</summary>
    public static IReadOnlyList<string[]> TableRows(string text)
    {
        var rows = new List<string[]>();
        var inTable = false;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith('|'))
            {
                inTable = false;
                continue;
            }

            if (Regex.IsMatch(line, @"^\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)*\|?$"))
            {
                inTable = true;
                continue;
            }

            if (inTable)
            {
                rows.Add(line.Trim('|').Split('|').Select(c => c.Trim()).ToArray());
            }
        }

        return rows;
    }

    /// <summary>Заповнені рядки: щонайменше дві непорожні клітинки і жодна не є заглушкою.</summary>
    public static int FilledRows(string text) =>
        TableRows(text).Count(cells =>
            cells.Count(c => c.Length > 0) >= 2 &&
            !cells.Any(c => Regex.IsMatch(c, @"^(\?|…|\.\.\.|TODO|TBD|—\s*\?|_+)$", RegexOptions.IgnoreCase)));

    /// <summary>Кількість різних ідентифікаторів за шаблоном (BR-01, I-1, P-3 …).</summary>
    public static int DistinctIds(string text, string prefix) =>
        Regex.Matches(text, $@"(?<![A-Za-zА-Яа-яІіЇїЄєҐґ0-9-]){Regex.Escape(prefix)}-?(\d+)\b")
            .Select(m => int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))
            .Distinct()
            .Count();

    /// <summary>Кількість заголовків рівня 2–3 (канваси, розділи).</summary>
    public static int Headings(string text, int level) =>
        Regex.Matches(text, $@"^\s*{new string('#', level)}\s+\S", RegexOptions.Multiline).Count;

    /// <summary>Термінів у глосарії: рядки таблиці, або заголовки ###, або пункти списку «- **Термін**».</summary>
    public static int GlossaryTerms(string text) =>
        new[]
        {
            FilledRows(text),
            Headings(text, 3),
            Regex.Matches(text, @"^\s*[-*]\s+\*\*[^*]+\*\*", RegexOptions.Multiline).Count,
        }.Max();

    /// <summary>Файли ADR у docs/adr: 0001-*.md, 0002-*.md …</summary>
    public static IReadOnlyList<string> AdrFiles()
    {
        var dir = Repo.PathOf("docs", "adr");
        return Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*.md").Select(Path.GetFileName).Where(n => n is not null && Regex.IsMatch(n, @"^\d{4}-.+\.md$")).Select(n => n!).OrderBy(n => n, StringComparer.Ordinal).ToList()
            : [];
    }

    /// <summary>Перевірка звіту docs/labs/lab-0N.md: файл є і таблиця KPI заповнена.</summary>
    public static void RequireReport(int lab)
    {
        var rel = $"docs/labs/lab-0{lab}.md";
        var text = Read("docs", "labs", $"lab-0{lab}.md");
        Fail.Unless(text is not null,
            $"ЛР{lab}: немає звіту {rel}. Створіть його за шаблоном з інструкції ЛР{lab} (розділ «Звіт»): таблиця KPI «Показник — поріг — факт — де показано».");
        var rows = FilledRows(text!);
        Fail.IfBelow(rows, $"Lab{lab}.ReportRows", $"заповнених рядків у таблиці KPI звіту {rel}",
            $"інструкція ЛР{lab}, розділи «KPI» і «Звіт»: кожен KPI — окремий рядок таблиці Markdown з фактичним значенням і посиланням.");
    }
}
