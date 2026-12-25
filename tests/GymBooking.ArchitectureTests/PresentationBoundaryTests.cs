using System.Reflection;
using GymBooking.Domain;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation;
using NetArchTest.Rules;

namespace GymBooking.ArchitectureTests;

/// <summary>
/// Межа «ViewModel бачить лише DTO» (лекція 5, розділ 5.11).
/// Presentation може знати ідентифікатори, <see cref="Result"/>, <see cref="Error"/> і результати команд
/// на кшталт BookingOutcome — це мова контракту сценаріїв. Але сутності, агрегати, об'єкти-значення
/// та репозиторії залишаються всередині ядра: інакше ViewModel почне змінювати стан в обхід сценаріїв.
/// </summary>
public sealed class PresentationBoundaryTests
{
    /// <summary>Повні імена типів домену, які заборонені для Presentation.</summary>
    private static readonly HashSet<string> ForbiddenDomainTypes = DomainAssembly.Reference.GetTypes()
        .Where(t => IsEntity(t) || IsRepository(t) || IsValueObject(t))
        .Select(t => t.FullName!)
        .ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void Forbidden_set_is_not_empty()
    {
        // Захист від тесту, який завжди проходить: якщо правило відбору зламається,
        // множина стане порожньою і головний тест нічого не перевірятиме.
        ForbiddenDomainTypes.ShouldContain("GymBooking.Domain.Scheduling.ClassSession");
        ForbiddenDomainTypes.ShouldContain("GymBooking.Domain.Membership.IMemberRepository");
        ForbiddenDomainTypes.ShouldContain("GymBooking.Domain.Membership.PhoneNumber");
        ForbiddenDomainTypes.ShouldNotContain("GymBooking.Domain.Scheduling.ClassSessionId");
    }

    [Fact]
    public void View_models_use_only_dtos_and_identifiers()
    {
        // HaveDependencyOnAny порівнює повні імена типів, тож заборона ClassSession
        // не зачіпає дозволений ClassSessionId (перевірено пробним тестом, лекція 5, розділ 5.11).
        var result = Types.InAssembly(PresentationAssembly.Reference)
            .ShouldNot().HaveDependencyOnAny([.. ForbiddenDomainTypes])
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            "Presentation звертається до сутностей, об'єктів-значень або репозиторіїв: " +
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    private static bool IsEntity(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(Entity<>))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsRepository(Type type) => type.IsInterface && type.Name.EndsWith("Repository", StringComparison.Ordinal);

    /// <summary>Об'єкт-значення в нашому коді має фабрику <c>static Result&lt;T&gt; Create(...)</c>.</summary>
    private static bool IsValueObject(Type type) => type
        .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Any(m => m.Name == "Create" && m.ReturnType == typeof(Result<>).MakeGenericType(type));
}
