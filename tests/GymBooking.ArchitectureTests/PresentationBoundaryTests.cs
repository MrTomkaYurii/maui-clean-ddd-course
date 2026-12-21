using System.Reflection;
using GymBooking.Domain;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation;
using Mono.Cecil;
using NetArchTest.Rules;

namespace GymBooking.ArchitectureTests;

/// <summary>
/// Межа «ViewModel бачить лише DTO» (лекція 6, розділ 6.2).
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
        var result = Types.InAssembly(PresentationAssembly.Reference)
            .Should().MeetCustomRule(new NoReferencesTo(ForbiddenDomainTypes))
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

    /// <summary>
    /// Точне порівняння за повним іменем. Вбудоване HaveDependencyOn порівнює за префіксом,
    /// тож заборона «ClassSession» зачепила б і дозволений ClassSessionId.
    /// Правило переглядає сигнатури та інструкції IL, тобто й локальні змінні та виклики в тілах методів.
    /// </summary>
    private sealed class NoReferencesTo(IReadOnlySet<string> forbidden) : ICustomRule
    {
        public bool MeetsRule(TypeDefinition type) => !ReferencedTypes(type).Any(name => forbidden.Contains(name));

        private static IEnumerable<string> ReferencedTypes(TypeDefinition type)
        {
            foreach (var nested in type.NestedTypes.SelectMany(ReferencedTypes))
            {
                yield return nested;
            }

            if (type.BaseType is not null)
            {
                foreach (var name in Expand(type.BaseType)) yield return name;
            }

            foreach (var field in type.Fields)
            {
                foreach (var name in Expand(field.FieldType)) yield return name;
            }

            foreach (var method in type.Methods)
            {
                foreach (var name in Expand(method.ReturnType)) yield return name;
                foreach (var parameter in method.Parameters)
                {
                    foreach (var name in Expand(parameter.ParameterType)) yield return name;
                }

                if (!method.HasBody) continue;

                foreach (var variable in method.Body.Variables)
                {
                    foreach (var name in Expand(variable.VariableType)) yield return name;
                }

                foreach (var instruction in method.Body.Instructions)
                {
                    var referenced = instruction.Operand switch
                    {
                        TypeReference t => Expand(t),
                        MethodReference m => Expand(m.DeclaringType).Concat(Expand(m.ReturnType))
                            .Concat(m.Parameters.SelectMany(p => Expand(p.ParameterType))),
                        FieldReference f => Expand(f.DeclaringType).Concat(Expand(f.FieldType)),
                        _ => [],
                    };
                    foreach (var name in referenced) yield return name;
                }
            }
        }

        private static IEnumerable<string> Expand(TypeReference type)
        {
            switch (type)
            {
                case GenericInstanceType generic:
                    yield return generic.ElementType.FullName;
                    foreach (var name in generic.GenericArguments.SelectMany(Expand)) yield return name;
                    break;
                case TypeSpecification specification:
                    foreach (var name in Expand(specification.ElementType)) yield return name;
                    break;
                default:
                    yield return type.FullName.Replace('/', '+');
                    break;
            }
        }
    }
}
