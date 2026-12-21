using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services) =>
        services.AddTransient<ScheduleViewModel>();
}
