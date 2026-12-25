using System.Reflection;
using GymBooking.Application;
using GymBooking.Domain.Scheduling;
using GymBooking.Presentation;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace GymBooking.ArchitectureTests;

public class DependencyRuleTests
{
    private const string App = "GymBooking.Application";
    private const string Infra = "GymBooking.Infrastructure";
    private const string Ui = "GymBooking.Presentation";
    private const string MauiApp = "GymBooking.Maui";
    private const string MauiLib = "Microsoft.Maui";
    private const string Database = "Microsoft.Data.Sqlite";

    [Fact]
    public void Domain_depends_on_no_other_layer() =>
        ShouldNotDependOn(typeof(ClassSession).Assembly, App, Infra, Ui, MauiApp, MauiLib, Database);

    [Fact]
    public void Application_does_not_know_who_implements_its_ports() =>
        ShouldNotDependOn(typeof(IScheduleSource).Assembly, Infra, Ui, MauiApp, MauiLib, Database);

    [Fact]
    public void Presentation_does_not_know_storage_or_maui() =>
        ShouldNotDependOn(typeof(ScheduleViewModel).Assembly, Infra, MauiApp, MauiLib, Database);

    private static void ShouldNotDependOn(Assembly assembly, params string[] forbidden)
    {
        // Захист від порожньої перевірки: у збірці справді є що перевіряти.
        Types.InAssembly(assembly).GetTypes().ShouldNotBeEmpty();

        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();
        result.IsSuccessful.ShouldBeTrue(
            $"Порушники: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
