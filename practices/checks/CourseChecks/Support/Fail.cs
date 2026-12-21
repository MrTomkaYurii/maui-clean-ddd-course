using Xunit.Sdk;

namespace CourseChecks.Support;

/// <summary>Повідомлення про невиконану вимогу. Кожне каже, що не так, і де дивитися (номер лаби).</summary>
public static class Fail
{
    public static Exception Now(string message) => new CourseCheckException(message);

    /// <summary>Падає, якщо умова хибна.</summary>
    public static void Unless(bool condition, string message)
    {
        if (!condition)
        {
            throw Now(message);
        }
    }

    /// <summary>Падає з переліком усіх знайдених порушень (а не лише першого).</summary>
    public static void IfAny(IEnumerable<string> problems, string header, int max = 25)
    {
        var list = problems.Distinct().ToList();
        if (list.Count == 0)
        {
            return;
        }

        var shown = list.Take(max).Select(p => "  • " + p);
        var tail = list.Count > max ? $"\n  … і ще {list.Count - max}" : string.Empty;
        throw Now($"{header}\n{string.Join("\n", shown)}{tail}");
    }

    /// <summary>Перевірка «щонайменше N» з порогом із Thresholds (ключ можна змінити в checks/thresholds.json).</summary>
    public static void IfBelow(int actual, string key, string what, string whereToLook, IEnumerable<string>? found = null)
    {
        var min = Thresholds.Get(key);
        if (actual >= min)
        {
            return;
        }

        var list = found?.Take(30).ToList();
        var foundText = list is { Count: > 0 } ? $"\nЗнайдено: {string.Join(", ", list)}." : string.Empty;
        throw Now($"{Lab(key)}: {what} — {actual}, потрібно щонайменше {min} (поріг {key}).{foundText}\nДе дивитися: {whereToLook}");
    }

    private static string Lab(string key) => key.StartsWith("Lab", StringComparison.Ordinal) && key.Length > 3 ? "ЛР" + key[3] : key;
}
