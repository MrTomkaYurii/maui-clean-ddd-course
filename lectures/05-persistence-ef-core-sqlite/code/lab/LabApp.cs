using GymBooking.Application;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Membership;
using GymBooking.Infrastructure;
using GymBooking.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace StorageLab;

/// <summary>
/// Справжній застосунок без екрана: ті самі Application та Infrastructure, що й на планшеті, але файл бази тимчасовий.
/// Кожен виклик SendAsync працює у власній області, як окремий дотик адміністратора.
/// </summary>
public sealed class LabApp : IAsyncDisposable
{
    public static readonly TimeSpan Winter = TimeSpan.FromHours(2);

    /// <summary>Понеділок, 18 січня 2027 року, 08:00 за часом студії.</summary>
    public static readonly DateTimeOffset Monday8 = new(2027, 1, 18, 8, 0, 0, Winter);

    private readonly ServiceProvider _root;
    private readonly SqlSink _sql = new();

    public LabApp(TempDatabase file, Action<IServiceCollection>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(file);
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(_sql));
        services.AddApplication();
        services.AddInfrastructure(file.ConnectionString);
        services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
        configure?.Invoke(services);
        _root = services.BuildServiceProvider(validateScopes: true);
    }

    public LabClock Clock { get; } = new(Monday8);

    /// <summary>Тексти SQL, виконані з моменту останнього TakeSql.</summary>
    public IReadOnlyList<string> TakeSql() => _sql.Take();

    public AsyncServiceScope NewScope() => _root.CreateAsyncScope();

    /// <summary>Те, що робить застосунок під час запуску: міграції й недоставлені події.</summary>
    public async Task StartAsync()
    {
        await using var scope = NewScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
    }

    public async Task<TResult> SendAsync<TCommand, TResult>(TCommand command) where TCommand : ICommand<TResult>
    {
        await using var scope = NewScope();
        var result = await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync<TCommand, TResult>(command);
        return result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error.Message);
    }

    public async Task SendAsync<TCommand>(TCommand command) where TCommand : ICommand
    {
        await using var scope = NewScope();
        var result = await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error.Message);
        }
    }

    public async Task<T> ReadAsync<T>(Func<GymBookingDbContext, Task<T>> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        await using var scope = NewScope();
        return await read(scope.ServiceProvider.GetRequiredService<GymBookingDbContext>());
    }

    public async Task<ClassSessionId> SessionAsync(int capacity, DateTimeOffset? start = null, string title = "Йога")
    {
        var trainer = await SendAsync<AddTrainer, TrainerId>(new AddTrainer("Марія Савчук"));
        var hall = await SendAsync<AddHall, HallId>(new AddHall($"Зала {Guid.NewGuid():N}"[..12], 20));
        return await SendAsync<ScheduleSession, ClassSessionId>(new ScheduleSession(
            title, trainer.Value, hall.Value, start ?? Monday8.AddHours(11), TimeSpan.FromHours(1), capacity));
    }

    public async Task<MemberId> MemberAsync(string name, int number)
    {
        var member = await SendAsync<RegisterMember, MemberId>(new RegisterMember(name, $"+38050{number:D7}"));
        await SendAsync<PurchaseMembership, MembershipId>(new PurchaseMembership(
            member.Value, "Стандарт", 10, 30, new DateOnly(2027, 1, 18)));
        return member;
    }

    public Task<BookingOutcome> BookAsync(ClassSessionId session, MemberId member) =>
        SendAsync<BookSession, BookingOutcome>(new BookSession(session.Value, member.Value));

    public ValueTask DisposeAsync() => _root.DisposeAsync();

    private sealed class SqlSink : ILoggerProvider, ILogger
    {
        private readonly List<string> _commands = [];

        public ILogger CreateLogger(string categoryName) =>
            categoryName == "Microsoft.EntityFrameworkCore.Database.Command"
                ? this
                : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public List<string> Take()
        {
            lock (_commands)
            {
                var copy = _commands.ToList();
                _commands.Clear();
                return copy;
            }
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (eventId.Id == Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted.Id)
            {
                lock (_commands)
                {
                    _commands.Add(TempDatabase.Tidy(formatter(state, exception)));
                }
            }
        }

        public void Dispose()
        {
        }
    }
}

/// <summary>Годинник, який стоїть, доки його не пересунуть.</summary>
public sealed class LabClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override TimeZoneInfo LocalTimeZone { get; } = GymBooking.Infrastructure.Time.StudioTimeZone.Resolve();

    public override DateTimeOffset GetUtcNow() => _now.ToUniversalTime();

    public void SetTo(DateTimeOffset moment) => _now = moment;
}
