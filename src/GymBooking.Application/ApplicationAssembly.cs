using System.Reflection;

namespace GymBooking.Application;

/// <summary>Маркер збірки шару застосунку.</summary>
public static class ApplicationAssembly
{
    public static readonly Assembly Reference = typeof(ApplicationAssembly).Assembly;
}
