using System.Reflection;

namespace GymBooking.Lab;

/// <summary>Сторож у кілька рядків: читає, на що посилається зібраний проєкт.</summary>
public static class ReferenceGuard
{
    public static string[] FindForbidden(Assembly assembly, params string[] forbiddenPrefixes) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => forbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToArray();
}

public class ReferenceGuardTests
{
    private static readonly Assembly ThisProject = typeof(ReferenceGuardTests).Assembly;

    [Fact]
    public void Lab_does_not_touch_the_database() =>
        ReferenceGuard.FindForbidden(ThisProject, "Microsoft.Data.Sqlite").ShouldBeEmpty();

    [Fact]
    public void Guard_really_sees_references() =>
        ReferenceGuard.FindForbidden(ThisProject, "Shouldly").ShouldBe(["Shouldly"]);
}
