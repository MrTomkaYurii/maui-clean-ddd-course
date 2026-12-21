using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddTransient<BookSession>()
            .AddTransient<CancelBooking>();
}
