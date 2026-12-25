namespace GymBooking.Maui;

/// <summary>
/// Прапорці збірки. Константу DEMO_DATA визначає .csproj: у Debug вона є завжди, у Release —
/// лише якщо збирати з -p:DemoData=true (наприклад, навчальний APK для студентів).
/// Константа, а не налаштування в рантаймі: у релізному пакеті немає способу ввімкнути демодані випадково.
/// </summary>
internal static class BuildFlags
{
#if DEMO_DATA
    public const bool DemoData = true;
#else
    public const bool DemoData = false;
#endif

    /// <summary>
    /// Адреса сервера студії або <c>null</c>, якщо база живе на пристрої. Задається під час збирання:
    /// <c>dotnet build -p:StudioServer=http://10.0.2.2:5080</c>.
    /// </summary>
    public static Uri? StudioServer { get; } = typeof(BuildFlags).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), inherit: false)
        .Cast<System.Reflection.AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == "StudioServer")?.Value is { Length: > 0 } address
            ? new Uri(address)
            : null;

#if DEBUG
    public const bool Debug = true;
#else
    public const bool Debug = false;
#endif
}
