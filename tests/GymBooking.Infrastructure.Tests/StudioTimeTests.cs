using GymBooking.Application;
using GymBooking.Application.Common;
using GymBooking.Infrastructure.Time;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Tests;

public class StudioTimeTests
{
    [Fact]
    public void Studio_zone_is_found_in_the_platform_database_and_follows_kyiv_rules()
    {
        var zone = StudioTimeZone.Resolve();

        zone.GetUtcOffset(new DateTime(2027, 1, 15, 12, 0, 0, DateTimeKind.Unspecified)).ShouldBe(TimeSpan.FromHours(2));
        zone.GetUtcOffset(new DateTime(2027, 7, 15, 12, 0, 0, DateTimeKind.Unspecified)).ShouldBe(TimeSpan.FromHours(3));
    }

    [Fact]
    public void Infrastructure_replaces_the_system_clock_with_the_studio_clock()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure("Data Source=:memory:");
        using var provider = services.BuildServiceProvider();

        var time = provider.GetRequiredService<TimeProvider>();

        time.ShouldBeOfType<StudioTimeProvider>();
        time.StartOfDay(new DateOnly(2027, 7, 1)).Offset.ShouldBe(TimeSpan.FromHours(3));
    }
}
