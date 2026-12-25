using GymBooking.Application;
using GymBooking.Domain;
using GymBooking.Infrastructure;
using GymBooking.Presentation;
using NetArchTest.Rules;

namespace GymBooking.ArchitectureTests;

/// <summary>
/// Правило залежностей Clean Architecture у вигляді тестів.
/// Кожен тест формулює одну заборону: «типи шару X не можуть залежати від Y».
/// Якщо хтось порушить правило, CI покаже, які саме типи винні.
/// </summary>
public sealed class DependencyRuleTests
{
    [Fact]
    public void Domain_does_not_depend_on_other_layers()
    {
        var result = Types.InAssembly(DomainAssembly.Reference)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.Application, Layers.Infrastructure, Layers.Presentation, Layers.Maui)
            .GetResult();

        AssertSuccess(result);
    }

    [Fact]
    public void Domain_does_not_depend_on_frameworks()
    {
        var result = Types.InAssembly(DomainAssembly.Reference)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.EntityFramework, Layers.MauiFramework, Layers.Mvvm)
            .GetResult();

        AssertSuccess(result);
    }

    [Fact]
    public void Application_depends_only_on_domain()
    {
        var result = Types.InAssembly(ApplicationAssembly.Reference)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.Infrastructure, Layers.Presentation, Layers.Maui,
                Layers.EntityFramework, Layers.MauiFramework, Layers.Mvvm)
            .GetResult();

        AssertSuccess(result);
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_ui()
    {
        var result = Types.InAssembly(InfrastructureAssembly.Reference)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.Presentation, Layers.Maui, Layers.MauiFramework, Layers.Mvvm)
            .GetResult();

        AssertSuccess(result);
    }

    [Fact]
    public void Presentation_does_not_depend_on_infrastructure_or_maui()
    {
        var result = Types.InAssembly(PresentationAssembly.Reference)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.Infrastructure, Layers.Maui, Layers.EntityFramework, Layers.MauiFramework)
            .GetResult();

        AssertSuccess(result);
    }

    /// <summary>
    /// Адаптери EF Core (репозиторії, одиниця роботи, моделі читання) закриті модифікатором internal.
    /// Решта рішення бачить лише порти, тож обійти репозиторій чи одиницю роботи неможливо навіть випадково.
    /// </summary>
    [Fact]
    public void Persistence_adapters_are_hidden_behind_ports()
    {
        var result = Types.InAssembly(InfrastructureAssembly.Reference)
            .That().ResideInNamespace("GymBooking.Infrastructure.Persistence.Repositories")
            .Or().ResideInNamespace("GymBooking.Infrastructure.Persistence.Queries")
            .Or().HaveName("EfUnitOfWork")
            .ShouldNot().BePublic()
            .GetResult();

        AssertSuccess(result);
    }

    private static void AssertSuccess(NetArchTest.Rules.TestResult result)
    {
        var offenders = result.FailingTypeNames ?? [];
        result.IsSuccessful.ShouldBeTrue(
            $"Порушено правило залежностей. Типи-порушники: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Only_application_knows_the_mediator_library()
    {
        // MediatR схований за IDispatcher: заміна бібліотеки має зачепити лише Application.
        foreach (var assembly in new[]
        {
            typeof(GymBooking.Domain.SharedKernel.Result).Assembly,
            typeof(GymBooking.Presentation.DependencyInjection).Assembly,
        })
        {
            assembly.GetReferencedAssemblies().Select(a => a.Name).ShouldNotContain(n => n!.StartsWith("MediatR"));
        }
    }
}
