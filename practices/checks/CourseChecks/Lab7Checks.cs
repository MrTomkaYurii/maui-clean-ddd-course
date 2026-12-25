using System.Text.RegularExpressions;

namespace CourseChecks;

/// <summary>ЛР7 «Застосунок цілком: екран, сервер, база».</summary>
[UpTo(7)]
public sealed class Lab7Checks
{
    private const string Where = "інструкція ЛР7";

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Проєкт_Client_знає_лише_Presentation()
    {
        var p = Repo.Product;
        var client = Repo.Require("Client", 7);
        var problems = Repo.ProjectReferences(Repo.CsprojOf("Client"))
            .Except([$"{p}.Presentation", $"{p}.Application"], StringComparer.Ordinal)
            .Select(r => $"{p}.Client → {r}: заборонене посилання")
            .Concat(Arch.Violations(client, [$"{p}.Infrastructure", $"{p}.Api", $"{p}.Maui", "Microsoft.Maui", "Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite"]));
        Fail.IfAny(problems,
            $"ЛР7: клієнт сервера не знає ні бази, ні MAUI, ні самого сервера ({Where}). Порушення:");
        Fail.Unless(!Repo.HasSrc("Maui") || Repo.ProjectReferences(Repo.CsprojOf("Maui")).Contains($"{p}.Client"),
            $"ЛР7: src/{p}.Maui не посилається на {p}.Client, тож застосунок не може звернутися до сервера ({Where}).");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Друга_реалізація_порту_ISender()
    {
        var p = Repo.Product;
        var client = Repo.Require("Client", 7);
        var port = Repo.TypesOf(Repo.Require("Presentation", 7)).FirstOrDefault(t => t.IsInterface && t.Name == "ISender");
        Fail.Unless(port is not null, $"ЛР7: у src/{p}.Presentation немає порту ISender, з якого почався ЛР6 ({Where}).");
        Fail.Unless(Repo.TypesOf(client).Any(t => t.IsClass && !t.IsAbstract && port!.IsAssignableFrom(t)),
            $"ЛР7: у src/{p}.Client немає класу, що реалізує {port!.FullName}: саме він замінює локальну роботу зверненням до сервера ({Where}).");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Токен_лише_в_захищеному_сховищі()
    {
        var p = Repo.Product;
        var sources = Repo.CsFiles(Repo.PathOf("src")).Select(f => (Path: f, Code: Repo.CodeWithoutComments(f))).ToList();
        Fail.IfAny(sources.Where(f => Regex.IsMatch(f.Code, @"\bPreferences\b[^;]{0,120}[Tt]oken")).Select(f => Repo.Relative(f.Path)),
            $"ЛР7: токен входу не можна класти в Preferences: це звичайний файл ({Where}). Знайдено в:");
        Fail.Unless(sources.Any(f => f.Code.Contains("SecureStorage", StringComparison.Ordinal)),
            $"ЛР7: у src/{p}.Maui не знайдено SecureStorage: токен має зберігатися в захищеному сховищі пристрою ({Where}).");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Тести_застосунок_і_сервер()
    {
        var p = Repo.Product;
        Fail.Unless(Repo.HasTests("Api.Tests") && Repo.ProjectReferences(Path.Combine(Repo.TestsDir("Api.Tests"), $"{p}.Api.Tests.csproj")).Contains($"{p}.Client"),
            $"ЛР7: tests/{p}.Api.Tests має посилатися на {p}.Client, щоб перевіряти застосунок і сервер разом ({Where}).");
        Fail.IfBelow(Repo.CountTests("Api.Tests"), "Lab7.ApiTests",
            $"тестів у tests/{p}.Api.Tests (тести сервера з ЛР4 разом із новими тестами «застосунок і сервер»)", $"{Where}.");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Рішення_записано()
    {
        Fail.IfAny(Docs.MissingOrEmpty(["docs/design/12-client-server.md"]),
            $"ЛР7: потрібен документ про застосунок і сервер ({Where}):");
    }

    [Fact]
    [Trait("Lab", "7")]
    public void ЛР7_Звіт() => Docs.RequireReport(7);
}
