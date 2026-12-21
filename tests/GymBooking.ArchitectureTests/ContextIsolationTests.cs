using System.Reflection;
using GymBooking.Application;
using GymBooking.Domain;
using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure;
using NetArchTest.Rules;

namespace GymBooking.ArchitectureTests;

/// <summary>
/// Правила між контекстами з карти контекстів (лекція 2, таблиця 2.44, лістинг 2.11).
/// Правила між шарами перевіряє <see cref="DependencyRuleTests"/>; тут — горизонтальні межі.
/// Пари для Application почнуть щось перевіряти, коли в лекції 4 з'являться сценарії;
/// до того порожній набір типів вважається успішним.
/// </summary>
public sealed class ContextIsolationTests
{
    private static readonly Assembly[] Assemblies =
    [
        typeof(DomainAssembly).Assembly,
        typeof(ApplicationAssembly).Assembly,
        typeof(InfrastructureAssembly).Assembly,
    ];

    public static TheoryData<string, string> ForbiddenPairs => new()
    {
        { "GymBooking.Domain.Scheduling", "GymBooking.Domain.Membership" },
        { "GymBooking.Domain.Membership", "GymBooking.Domain.Scheduling" },
        { "GymBooking.Application.Scheduling", "GymBooking.Domain.Membership" },
        { "GymBooking.Application.Scheduling", "GymBooking.Application.Membership" },
        { "GymBooking.Application.Membership", "GymBooking.Application.Scheduling" },
    };

    [Theory]
    [MemberData(nameof(ForbiddenPairs))]
    public void Context_does_not_depend_on_another_context(string from, string to)
    {
        var result = Types.InAssemblies(Assemblies)
            .That().ResideInNamespace(from)
            .ShouldNot().HaveDependencyOn(to)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"{from} не може залежати від {to}: " +
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Shared_kernel_does_not_depend_on_any_context()
    {
        var result = Types.InAssembly(DomainAssembly.Reference)
            .That().ResideInNamespace("GymBooking.Domain.SharedKernel")
            .ShouldNot().HaveDependencyOnAny("GymBooking.Domain.Scheduling", "GymBooking.Domain.Membership")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            "Спільне ядро не може знати про контексти: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Theory]
    [InlineData(typeof(Booking))]
    [InlineData(typeof(WaitlistEntry))]
    public void Child_entities_cannot_be_created_outside_the_aggregate(Type childEntity)
    {
        // Записи і місця в листі очікування не мають публічних конструкторів: створити їх можна
        // лише через ClassSession.Book, який перевіряє інваріанти I1–I3.
        childEntity.GetConstructors().ShouldBeEmpty(
            $"{childEntity.Name} має створюватися лише коренем агрегата ClassSession.");
    }
}
