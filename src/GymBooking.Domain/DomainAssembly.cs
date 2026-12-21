using System.Reflection;

namespace GymBooking.Domain;

/// <summary>
/// Маркер збірки доменного шару. Потрібен архітектурним тестам і реєстрації сервісів,
/// щоб звертатися до збірки за типом, а не за рядком з її назвою.
/// </summary>
public static class DomainAssembly
{
    public static readonly Assembly Reference = typeof(DomainAssembly).Assembly;
}
