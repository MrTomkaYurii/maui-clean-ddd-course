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

#if DEBUG
    public const bool Debug = true;
#else
    public const bool Debug = false;
#endif
}
