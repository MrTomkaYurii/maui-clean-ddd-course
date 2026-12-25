using Microsoft.Extensions.DependencyInjection;

namespace Shop.Demos;

public abstract class Numbered
{
    private static int _next;
    public int Number { get; } = Interlocked.Increment(ref _next);
    public static void Reset() => _next = 0;
}

public sealed class PriceList : Numbered;
public sealed class Basket : Numbered;
public sealed class Receipt : Numbered;

/// <summary>Захоплена залежність: довгоживучий об'єкт тримає короткоживучий.</summary>
public sealed class Greeter(Basket basket)
{
    public int BasketNumber => basket.Number;
}

public static class Lifetimes
{
    public static void Run()
    {
        Numbered.Reset();
        var services = new ServiceCollection();
        services.AddSingleton<PriceList>();
        services.AddScoped<Basket>();
        services.AddTransient<Receipt>();
        using var root = services.BuildServiceProvider();

        foreach (var customer in new[] { "Ганна", "Петро" })
        {
            using var scope = root.CreateScope();
            var s = scope.ServiceProvider;
            Console.WriteLine($"{customer}: прайс {Id<PriceList>(s)}, {Id<PriceList>(s)};  "
                + $"кошик {Id<Basket>(s)}, {Id<Basket>(s)};  "
                + $"чек {Id<Receipt>(s)}, {Id<Receipt>(s)}");
        }

        static int Id<T>(IServiceProvider s) where T : Numbered => s.GetRequiredService<T>().Number;
    }

    public static void Captive()
    {
        var services = new ServiceCollection();
        services.AddScoped<Basket>();
        services.AddSingleton<Greeter>();

        Numbered.Reset();
        using (var careless = services.BuildServiceProvider())
        {
            foreach (var customer in new[] { "Ганна", "Петро" })
            {
                using var scope = careless.CreateScope();
                Console.WriteLine($"{customer}: кошик {scope.ServiceProvider.GetRequiredService<Greeter>().BasketNumber}");
            }
        }

        try
        {
            services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }
        catch (AggregateException ex)
        {
            Console.WriteLine(ex.InnerException!.InnerException?.Message ?? ex.InnerException.Message);
        }
    }
}
