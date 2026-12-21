using GymBooking.Domain.Scheduling;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace GymBooking.ArchitectureTests;

/// <summary>Межі між контекстами: стіни всередині одного проєкту, яких компілятор не бачить.</summary>
public class ContextIsolationTests
{
    [Theory]
    [InlineData("Scheduling", "Membership")]
    [InlineData("Membership", "Scheduling")]
    [InlineData("SharedKernel", "Scheduling")]
    [InlineData("SharedKernel", "Membership")]
    public void Context_does_not_know_another_context(string from, string to)
    {
        var types = Types.InAssembly(typeof(ClassSession).Assembly)
            .That().ResideInNamespace($"GymBooking.Domain.{from}");
        types.GetTypes().ShouldNotBeEmpty();

        var result = types.ShouldNot().HaveDependencyOn($"GymBooking.Domain.{to}").GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Порушники: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
