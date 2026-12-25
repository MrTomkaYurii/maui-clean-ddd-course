using GymBooking.Application;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Застосунок з усіма справжніми адаптерами, крім файлу бази: SQLite працює в оперативній пам'яті.
/// База живе, доки відкрите одне підключення, тому тест тримає його відкритим до кінця.
/// Кожна дія виконується в новій області (scope), тобто з новим DbContext, як окрема операція
/// на екрані. Тому тест бачить лише те, що справді дійшло до бази, а не об'єкти, які
/// лишилися в пам'яті трекера змін.
/// </summary>
public sealed class SqliteApp : IAsyncDisposable
{
    /// <summary>Понеділок, 1 лютого 2027 року, 09:00 за часом студії.</summary>
    public static readonly DateTimeOffset Monday9 = new(2027, 2, 1, 9, 0, 0, TimeSpan.FromHours(2));

    /// <summary>Вівторок, 2 лютого 2027 року, 18:00.</summary>
    public static readonly DateTimeOffset Tuesday18 = new(2027, 2, 2, 18, 0, 0, TimeSpan.FromHours(2));

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _root;

    private SqliteApp(Action<IServiceCollection>? configure)
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddLogging(logging => logging.AddProvider(Log));
        services.AddApplication();
        services.AddPersistence(options => options.UseSqlite(_connection));
        services.AddContextIntegration();
        configure?.Invoke(services);
        _root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    public FixedTimeProvider Clock { get; } = new(Monday9);

    public LogSink Log { get; } = new();

    /// <summary>
    /// Застосунок без підготовленої бази: тест оновлення сам доводить її до старої версії
    /// і лише потім запускає ініціалізацію (лекція 7, розділ 7.13).
    /// </summary>
    public static SqliteApp CreateEmpty() => new(configure: null);

    /// <summary>Створює застосунок і застосовує міграції, як це робить MAUI під час запуску.</summary>
    public static async Task<SqliteApp> StartAsync(Action<IServiceCollection>? configure = null)
    {
        var app = new SqliteApp(configure);
        await using var scope = app.NewScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        return app;
    }

    public AsyncServiceScope NewScope() => _root.CreateAsyncScope();

    /// <summary>Фабрика областей для адаптерів, яким потрібна окрема область на кожне повідомлення (ScopedSender).</summary>
    public IServiceScopeFactory ScopeFactory => _root.GetRequiredService<IServiceScopeFactory>();

    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command)
        where TCommand : ICommand<TResult>
    {
        await using var scope = NewScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync<TCommand, TResult>(command);
    }

    public async Task<Result> SendAsync<TCommand>(TCommand command)
        where TCommand : ICommand
    {
        await using var scope = NewScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command);
    }

    public async Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query)
        where TQuery : IQuery<TResult>
    {
        await using var scope = NewScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().QueryAsync<TQuery, TResult>(query);
    }

    /// <summary>Читання просто з бази в окремому контексті без трекера змін.</summary>
    public async Task<T> ReadAsync<T>(Func<GymBookingDbContext, Task<T>> read)
    {
        await using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return await read(db);
    }

    public async ValueTask DisposeAsync()
    {
        await _root.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
