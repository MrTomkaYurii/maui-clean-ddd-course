using GymBooking.Application;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services
            .AddSingleton<IScheduleSource, InMemoryScheduleSource>()
            .AddSingleton<IMemberDirectory, InMemoryMemberDirectory>()
            .AddSingleton(TimeProvider.System);
}
