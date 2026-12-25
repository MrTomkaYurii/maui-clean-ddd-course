namespace GymBooking.Presentation.Services;

/// <summary>
/// Версія встановленого застосунку (лекція 7, розділ 7.8). Звідки її взяти, знає лише MAUI:
/// на Android це versionName і versionCode з маніфесту, які збирання бере з .csproj.
/// </summary>
public interface IAppVersion
{
    /// <summary>Версія для людей, наприклад «1.1».</summary>
    string DisplayVersion { get; }

    /// <summary>Номер збірки, що лише зростає (versionCode на Android).</summary>
    string Build { get; }
}

/// <summary>
/// Журнал помилок на пристрої (лекція 7, розділ 7.8). Журнал не покидає пристрій сам:
/// людина свідомо надсилає його розробникові через системне меню «Поділитися».
/// </summary>
public interface IDiagnostics
{
    /// <returns><c>false</c>, якщо журнал порожній і ділитися нічим.</returns>
    Task<bool> ShareLogAsync();
}

/// <summary>
/// Що робити під час запуску. Демонстраційну студію створюють лише навчальні збірки:
/// справжня студія не повинна отримати вигаданих клієнтів (лекція 7, розділ 7.8).
/// </summary>
public sealed record StartupOptions(bool SeedDemoData);
