using GymBooking.Application;
using GymBooking.Application.Abstractions.Events;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Domain;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Infrastructure.Persistence;
using GymBooking.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Outbox: подія зберігається в одній транзакції зі зміною агрегата, а доставляється після фіксації.
/// Тести перевіряють три результати доставки і повторну доставку після «падіння» застосунку.
/// </summary>
public class OutboxTests
{
    [Fact]
    public async Task Event_is_stored_with_the_change_and_marked_processed_after_delivery()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");

        await app.BookAsync(session, olena);

        var booked = await app.ReadAsync(db => db.OutboxMessages.SingleAsync(m => m.Type == nameof(MemberBooked)));
        booked.ProcessedAt.ShouldBe(SqliteApp.Monday9);
        booked.Attempts.ShouldBe(1);
        booked.Error.ShouldBeNull();
        booked.Payload.ShouldContain(olena.Value.ToString());
    }

    [Fact]
    public async Task Attendance_consumes_a_visit_through_the_policy_and_its_own_events_go_through_the_outbox_too()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        await app.BookAsync(session, olena);
        app.Clock.Advance(SqliteApp.Tuesday18 - SqliteApp.Monday9 + TimeSpan.FromMinutes(70));

        (await app.SendAsync(new MarkAttendance(session.Value, olena.Value))).IsSuccess.ShouldBeTrue();

        var membership = await app.ReadAsync(db => db.Memberships.SingleAsync());
        membership.RemainingVisits.ShouldBe(9);
        var types = await app.ReadAsync(db => db.OutboxMessages.Select(m => m.Type).ToListAsync());
        types.ShouldContain(nameof(AttendanceMarked));
        types.ShouldContain("VisitConsumed");
        (await app.ReadAsync(db => db.OutboxMessages.CountAsync(m => m.ProcessedAt == null))).ShouldBe(0);
    }

    [Fact]
    public async Task Business_error_of_a_handler_is_recorded_and_logged_but_not_retried()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        await app.BookAsync(session, olena);

        // Абонемент закінчився раніше, ніж адміністратор відмітив візит: політиці P2 нема з чого списати.
        await using (var scope = app.NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
            await db.Memberships.ExecuteDeleteAsync();
        }

        app.Clock.Advance(SqliteApp.Tuesday18 - SqliteApp.Monday9 + TimeSpan.FromMinutes(70));
        var marked = await app.SendAsync(new MarkAttendance(session.Value, olena.Value));

        marked.IsSuccess.ShouldBeTrue();
        var message = await app.ReadAsync(db => db.OutboxMessages.SingleAsync(m => m.Type == nameof(AttendanceMarked)));
        message.ProcessedAt.ShouldNotBeNull();
        message.Error.ShouldNotBeNull();
        app.Log.Entries.ShouldContain(e => e.Level == LogLevel.Warning && e.Message.Contains(nameof(AttendanceMarked)));
    }

    [Fact]
    public async Task Exception_in_a_handler_leaves_the_event_for_redelivery_and_does_not_undo_the_booking()
    {
        var crashing = new CrashOnce();
        await using var app = await SqliteApp.StartAsync(services =>
        {
            services.AddSingleton(crashing);
            services.AddEventHandler<MemberBooked, CrashOnce>();
        });
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");

        await app.BookAsync(session, olena);

        (await app.ReadAsync(db => db.Set<Booking>().CountAsync())).ShouldBe(1);
        var pending = await app.ReadAsync(db => db.OutboxMessages.SingleAsync(m => m.Type == nameof(MemberBooked)));
        pending.ProcessedAt.ShouldBeNull();
        pending.Attempts.ShouldBe(1);
        pending.Error!.ShouldContain("Сповіщення не надіслано");
        app.Log.Entries.ShouldContain(e => e.Level == LogLevel.Error);

        // Наступний запуск застосунку: ініціалізація дозавантажує подію, і цього разу обробник успішний.
        await using (var scope = app.NewScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        }

        crashing.Calls.ShouldBe(2);
        var delivered = await app.ReadAsync(db => db.OutboxMessages.SingleAsync(m => m.Type == nameof(MemberBooked)));
        delivered.ProcessedAt.ShouldNotBeNull();
        delivered.Attempts.ShouldBe(2);
    }

    [Fact]
    public async Task Redelivered_attendance_does_not_consume_a_second_visit()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        await app.BookAsync(session, olena);
        app.Clock.Advance(SqliteApp.Tuesday18 - SqliteApp.Monday9 + TimeSpan.FromMinutes(70));
        (await app.SendAsync(new MarkAttendance(session.Value, olena.Value))).IsSuccess.ShouldBeTrue();

        // Імітуємо «щонайменше один раз»: позначка доставки загубилася, і подія прийде ще раз.
        await using (var scope = app.NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
            await db.OutboxMessages
                .Where(m => m.Type == nameof(AttendanceMarked))
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.ProcessedAt, (DateTimeOffset?)null));
            (await scope.ServiceProvider.GetRequiredService<OutboxProcessor>().ProcessPendingAsync()).ShouldBe(1);
        }

        (await app.ReadAsync(db => db.Memberships.SingleAsync())).RemainingVisits.ShouldBe(9);
    }

    [Fact]
    public void Every_domain_event_can_go_through_the_outbox()
    {
        var eventTypes = typeof(DomainAssembly).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDomainEvent).IsAssignableFrom(t))
            .Select(t => t.Name);

        OutboxSerializer.KnownTypes.ShouldBe(eventTypes, ignoreOrder: true);
    }

    [Fact]
    public void Event_with_identifiers_and_a_list_survives_serialization()
    {
        var members = new List<MemberId> { MemberId.New(), MemberId.New() };
        var original = new SessionCancelled(
            ClassSessionId.New(), SqliteApp.Tuesday18, "Ремонт залу", members, SqliteApp.Monday9);

        var (type, payload) = OutboxSerializer.Serialize(original);
        var restored = OutboxSerializer.Deserialize(type, payload).ShouldBeOfType<SessionCancelled>();

        type.ShouldBe(nameof(SessionCancelled));
        restored.SessionId.ShouldBe(original.SessionId);
        restored.Start.ShouldBe(original.Start);
        restored.AffectedMembers.ShouldBe(members);
    }

    /// <summary>Обробник, що падає під час першої доставки, як надсилання сповіщення без мережі.</summary>
    private sealed class CrashOnce : IDomainEventHandler<MemberBooked>
    {
        public int Calls { get; private set; }

        public Task<Result> HandleAsync(MemberBooked domainEvent, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Calls == 1
                ? throw new InvalidOperationException("Сповіщення не надіслано: немає мережі.")
                : Task.FromResult(Result.Success());
        }
    }
}
