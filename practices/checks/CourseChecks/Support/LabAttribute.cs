using Xunit.v3;

namespace CourseChecks.Support;

/// <summary>
/// Додаткова ознака «UpTo»: тест лаби N отримує UpTo=N, N+1, …, 8.
/// Тож --filter-trait "UpTo=5" запускає одним викликом усі вимоги ЛР1–ЛР5 (вони кумулятивні).
/// Основна ознака кожного тесту — звичайний [Trait("Lab", "N")].
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class UpToAttribute(int lab) : Attribute, ITraitAttribute
{
    public const int LastLab = 8;

    public int Lab { get; } = lab;

    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits() =>
        Enumerable.Range(Lab, LastLab - Lab + 1)
            .Select(n => new KeyValuePair<string, string>("UpTo", n.ToString(System.Globalization.CultureInfo.InvariantCulture)))
            .ToList();
}
