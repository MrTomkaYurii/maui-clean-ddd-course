using System.Xml.Linq;

namespace GymBooking.ArchitectureTests;

/// <summary>
/// Другий рівень захисту: перевіряємо самі файли .csproj.
/// NetArchTest бачить лише типи, які реально використовуються, тож посилання на проєкт,
/// яким поки ніхто не скористався, він не помітить. Цей тест помітить.
/// </summary>
public sealed class ProjectReferenceTests
{
    [Theory]
    [InlineData("GymBooking.Domain", new string[0])]
    [InlineData("GymBooking.Application", new[] { "GymBooking.Domain" })]
    [InlineData("GymBooking.Infrastructure", new[] { "GymBooking.Application" })]
    [InlineData("GymBooking.Presentation", new[] { "GymBooking.Application" })]
    [InlineData("GymBooking.Client", new[] { "GymBooking.Presentation" })]
    [InlineData("GymBooking.Api", new[] { "GymBooking.Application", "GymBooking.Infrastructure" })]
    public void Project_references_only_allowed_layers(string project, string[] allowed)
    {
        var references = ReadProjectReferences(project);

        references.ShouldBeSubsetOf(allowed,
            $"{project} посилається на заборонені проєкти: {string.Join(", ", references.Except(allowed))}");
    }

    [Fact]
    public void Domain_has_no_package_references()
    {
        var packages = Load("GymBooking.Domain").Descendants("PackageReference").ToList();

        packages.ShouldBeEmpty("Доменний шар не повинен тягнути NuGet-пакети.");
    }

    private static string[] ReadProjectReferences(string project) =>
        Load(project).Descendants("ProjectReference")
            // У .csproj шляхи записані через зворотну косу риску. На Linux і macOS це не роздільник,
            // тому спершу нормалізуємо, інакше тест працюватиме лише на Windows.
            .Select(e => e.Attribute("Include")!.Value.Replace('\\', '/'))
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .ToArray();

    private static XDocument Load(string project)
    {
        var path = Path.Combine(FindRepositoryRoot(), "src", project, $"{project}.csproj");
        return XDocument.Load(path);
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "GymBooking.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Не знайдено корінь репозиторію (GymBooking.slnx).");
    }
}
