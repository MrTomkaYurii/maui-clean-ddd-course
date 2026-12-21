using System.Reflection;
using NetArchTest.Rules;

namespace CourseChecks.Support;

/// <summary>Обгортка над NetArchTest: повертає список порушень «тип → заборонена залежність».</summary>
public static class Arch
{
    /// <summary>Типи збірки, які мають залежність від будь-якого з просторів імен <paramref name="forbidden"/>.</summary>
    public static IReadOnlyList<string> Violations(Assembly assembly, IEnumerable<string> forbidden, Func<Type, bool>? sourceFilter = null)
    {
        var problems = new List<string>();
        foreach (var target in forbidden.Distinct())
        {
            var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOn(target).GetResult();
            if (result.IsSuccessful)
            {
                continue;
            }

            // Замикання й ітератори компілятор кладе у вкладені типи <>c…: звітуємо їхній зовнішній тип.
            var failing = (result.FailingTypes ?? []).Where(t => t is not null).Select(Visible).Distinct();
            if (sourceFilter is not null)
            {
                failing = failing.Where(sourceFilter);
            }

            problems.AddRange(failing.Select(t => $"{t.FullName} → {target}"));
        }

        return problems;
    }

    private static Type Visible(Type t)
    {
        while (t.Name.Contains('<', StringComparison.Ordinal) && t.DeclaringType is not null)
        {
            t = t.DeclaringType;
        }

        return t;
    }

    /// <summary>Посилання збірки на інші збірки, назви яких починаються з одного з префіксів.</summary>
    public static IReadOnlyList<string> ReferencedAssemblies(Assembly assembly, params string[] prefixes) =>
        assembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(n => prefixes.Any(p => n.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            .ToList();
}
