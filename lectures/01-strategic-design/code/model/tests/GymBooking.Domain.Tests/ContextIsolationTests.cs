using GymBooking.Domain.Scheduling;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace GymBooking.Domain.Tests;

/// <summary>Межі з карти контекстів: кожна заборонена пара, в обидва боки.</summary>
public class ContextIsolationTests
{
    [Theory]
    [InlineData("Scheduling", "Membership")]
    [InlineData("Membership", "Scheduling")]
    [InlineData("Scheduling", "Integration")]
    [InlineData("Membership", "Integration")]
    [InlineData("SharedKernel", "Scheduling")]
    [InlineData("SharedKernel", "Membership")]
    public void Context_does_not_see_the_other_one(string from, string to)
    {
        var types = Types.InAssembly(typeof(ClassSession).Assembly)
            .That().ResideInNamespace($"GymBooking.Domain.{from}");
        types.GetTypes().ShouldNotBeEmpty();

        var result = types.ShouldNot().HaveDependencyOn($"GymBooking.Domain.{to}").GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"{from} бачить {to}: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
