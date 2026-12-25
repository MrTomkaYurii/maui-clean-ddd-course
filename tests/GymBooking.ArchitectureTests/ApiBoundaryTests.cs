using GymBooking.Api.Endpoints;
using NetArchTest.Rules;

namespace GymBooking.ArchitectureTests;

/// <summary>Маршрути лише перекладають HTTP на команди й запити: до бази вони не ходять.</summary>
public sealed class ApiBoundaryTests
{
    [Fact]
    public void Endpoints_do_not_reach_past_the_dispatcher()
    {
        var result = Types.InAssembly(typeof(SessionEndpoints).Assembly)
            .That().ResideInNamespace("GymBooking.Api.Endpoints")
            .ShouldNot().HaveDependencyOnAny(Layers.EntityFramework, Layers.Infrastructure)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            "Маршрути мають надсилати команди, а не працювати з базою: "
            + string.Join(", ", result.FailingTypeNames ?? []));
    }
}
