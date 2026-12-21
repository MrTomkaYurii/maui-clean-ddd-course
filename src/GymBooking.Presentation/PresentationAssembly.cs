using System.Reflection;

namespace GymBooking.Presentation;

/// <summary>Маркер збірки презентаційного шару.</summary>
public static class PresentationAssembly
{
    public static readonly Assembly Reference = typeof(PresentationAssembly).Assembly;
}
