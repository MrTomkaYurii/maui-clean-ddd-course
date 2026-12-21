using System.Reflection;
using GymBooking.Domain.Scheduling;
using Shouldly;
using Xunit;

namespace GymBooking.Domain.Tests;

public class BorderByReflectionTests
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    [Fact]
    public void Scheduling_does_not_mention_Membership()
    {
        var offenders =
            from type in typeof(ClassSession).Assembly.GetTypes()
            where type.Namespace == "GymBooking.Domain.Scheduling"
            from used in type.GetFields(All).Select(f => f.FieldType)
                .Concat(type.GetMethods(All).Select(m => m.ReturnType))
                .Concat(type.GetMethods(All).SelectMany(m => m.GetParameters()).Select(p => p.ParameterType))
            where used.Namespace == "GymBooking.Domain.Membership"
            select $"{type.Name} знає {used.Name}";

        offenders.ShouldBeEmpty();
    }
}
