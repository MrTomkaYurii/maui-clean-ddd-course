using System.Reflection;

namespace GymBooking.Infrastructure;

/// <summary>Маркер збірки інфраструктурного шару.</summary>
public static class InfrastructureAssembly
{
    public static readonly Assembly Reference = typeof(InfrastructureAssembly).Assembly;
}
