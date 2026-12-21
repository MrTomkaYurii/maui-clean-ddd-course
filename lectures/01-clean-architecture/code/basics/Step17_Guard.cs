// Крок 1.7. Сторож правил у десяти рядках: на що насправді посилається збірка.
using System.Reflection;

namespace Basics.Step17;

public static class Guard
{
    public static string[] ForbiddenReferences(Assembly assembly, params string[] forbidden) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => forbidden.Any(f => name.StartsWith(f, StringComparison.Ordinal)))
            .ToArray();
}

public static class Demo
{
    public static void Run()
    {
        var self = typeof(Demo).Assembly;

        Check.That(Guard.ForbiddenReferences(self, "Microsoft.EntityFrameworkCore").Length == 0,
            "бази тут немає");

        var found = Guard.ForbiddenReferences(self, "Microsoft.Extensions");
        Check.That(found.Length > 0, "контейнер знайдено: " + string.Join(", ", found));
    }
}
