using GymBooking.Domain.Scheduling;

namespace GymBooking.Domain.Tests.Boundaries;

/// <summary>Сторож межі агрегата: перевіряє будову коду, а не поведінку.</summary>
public sealed class AggregateBoundaryTests
{
    [Theory]
    [InlineData(typeof(Booking))]
    [InlineData(typeof(WaitlistEntry))]
    public void Child_entities_cannot_be_created_outside_the_aggregate(Type childEntity) =>
        childEntity.GetConstructors().ShouldBeEmpty(
            $"{childEntity.Name} має створюватися лише коренем агрегата ClassSession.");

    [Fact]
    public void No_public_setter_in_the_model()
    {
        var open =
            from type in typeof(ClassSession).Assembly.GetExportedTypes()
            from property in type.GetProperties()
            where property.SetMethod is { IsPublic: true } setter && !IsInitOnly(setter)
            select $"{type.Name}.{property.Name}";

        open.ShouldBeEmpty();
    }

    private static bool IsInitOnly(System.Reflection.MethodInfo setter) =>
        setter.ReturnParameter.GetRequiredCustomModifiers()
            .Contains(typeof(System.Runtime.CompilerServices.IsExternalInit));
}
