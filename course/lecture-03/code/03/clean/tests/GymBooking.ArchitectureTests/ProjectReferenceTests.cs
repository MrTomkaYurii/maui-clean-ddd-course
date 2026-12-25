using System.Xml.Linq;
using Shouldly;
using Xunit;

namespace GymBooking.ArchitectureTests;

/// <summary>Другий сторож: читає самі файли .csproj і бачить навіть те, чим ще ніхто не скористався.</summary>
public class ProjectReferenceTests
{
    [Theory]
    [InlineData("GymBooking.Domain", new string[0])]
    [InlineData("GymBooking.Application", new[] { "GymBooking.Domain" })]
    [InlineData("GymBooking.Infrastructure", new[] { "GymBooking.Application" })]
    [InlineData("GymBooking.Presentation", new[] { "GymBooking.Application" })]
    public void Project_references_only_allowed_layers(string project, string[] allowed)
    {
        var references = Load(project).Descendants("ProjectReference")
            .Select(e => e.Attribute("Include")!.Value.Replace('\\', '/'))
            .Select(path => Path.GetFileNameWithoutExtension(path));

        references.ShouldBeSubsetOf(allowed);
    }

    [Fact]
    public void Domain_has_no_packages() =>
        Load("GymBooking.Domain").Descendants("PackageReference")
            .ShouldBeEmpty("Домен не повинен тягнути пакети NuGet.");

    private static XDocument Load(string project) =>
        XDocument.Load(Path.Combine(FindSolutionFolder(), "src", project, $"{project}.csproj"));

    private static string FindSolutionFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "GymBooking.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("Не знайдено GymBooking.slnx.");
    }
}
