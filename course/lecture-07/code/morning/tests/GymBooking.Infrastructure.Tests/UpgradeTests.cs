using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Domain.Membership;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Оновлення застосунку поверх бази попередньої версії (лекція 7, розділ 7.13).
/// Найдорожча помилка релізу — нова версія, яка не відкриває дані старої. Тому тест
/// створює базу саме такою, якою її залишила версія 1.0, і лише потім запускає ініціалізацію 1.1.
/// </summary>
public sealed class UpgradeTests
{
    private const string Version10 = "20261221165623_InitialCreate";

    [Fact]
    public async Task Version_1_1_opens_a_version_1_0_database_and_keeps_every_member()
    {
        await using var app = SqliteApp.CreateEmpty();
        var olenaId = Guid.NewGuid();
        var ihorId = Guid.NewGuid();
        await using (var scope = app.NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
            await db.GetService<IMigrator>().MigrateAsync(Version10);

            // Рядки такі, якими їх записала версія 1.0: колонки SearchKey ще немає.
            var registered = SqliteApp.Monday9.UtcTicks;
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Members (Id, Name, Phone, RegisteredAt, Version) VALUES ({olenaId.ToString().ToUpperInvariant()}, 'Олена Шевчук', '+380501112233', {registered}, 3)");
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Members (Id, Name, Phone, RegisteredAt, Version) VALUES ({ihorId.ToString().ToUpperInvariant()}, 'Ігор Мельник', '+380671234567', {registered}, 1)");
        }

        await using (var scope = app.NewScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        }

        var members = await app.ReadAsync(db => db.Members.OrderBy(m => m.Name).ToListAsync());
        members.Select(m => (m.Id.Value, m.Name.Value, m.Phone.Value, m.RegisteredAt)).ShouldBe(
        [
            (ihorId, "Ігор Мельник", "+380671234567", SqliteApp.Monday9),
            (olenaId, "Олена Шевчук", "+380501112233", SqliteApp.Monday9),
        ]);
        var keys = await app.ReadAsync(db => db.Members
            .Select(m => EF.Property<string>(m, MemberSearchKey.PropertyName)).OrderBy(k => k).ToListAsync());
        keys.ShouldBe(["ігор мельник\n+380671234567", "олена шевчук\n+380501112233"], ignoreOrder: true);
        app.Log.Entries.Select(e => e.Message).ShouldContain(m => m.Contains("Заповнено ключі пошуку для клієнтів: 2", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Memberships_and_waiting_events_of_version_1_0_survive_the_upgrade()
    {
        await using var app = SqliteApp.CreateEmpty();
        var olena = Guid.NewGuid().ToString().ToUpperInvariant();
        var membership = Guid.NewGuid().ToString().ToUpperInvariant();
        var registered = SqliteApp.Monday9.UtcTicks;
        var payload = $$"""
            {"SessionId":{"Value":"{{Guid.NewGuid()}}"},"BookingId":{"Value":"{{Guid.NewGuid()}}"},
             "MemberId":{"Value":"{{olena.ToLowerInvariant()}}"},"SessionDate":"2027-02-01","MarkedAt":"2027-02-01T18:10:00+02:00"}
            """;
        await using (var scope = app.NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
            await db.GetService<IMigrator>().MigrateAsync(Version10);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Members (Id, Name, Phone, RegisteredAt, Version) VALUES ({olena}, 'Олена Шевчук', '+380501112233', {registered}, 1)");
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO Memberships (Id, MemberId, RemainingVisits, IsExpired, Version, ConsumedBookings,
                    PlanName, PlanVisits, PlanDurationDays, ValidFrom, ValidTo)
                VALUES ({membership}, {olena}, 8, 0, 1, '', 'Стандарт', 8, 30, '2027-02-01', '2027-03-02')
                """);

            // Планшет вимкнувся одразу після відмітки: подія версії 1.0 ще не доставлена.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO OutboxMessages (Id, Type, Payload, OccurredAt, Attempts) VALUES ({Guid.NewGuid().ToString().ToUpperInvariant()}, 'AttendanceMarked', {payload}, {registered}, 0)");
        }

        await using (var scope = app.NewScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        }

        var kept = await app.ReadAsync(db => db.Memberships.SingleAsync());
        kept.Plan.Name.ShouldBe("Стандарт");
        kept.Plan.StartsBefore.ShouldBeNull();       // порожня колонка: без обмеження годин
        kept.RemainingVisits.ShouldBe(7);            // стару подію доставлено, візит списано
        var waiting = await app.ReadAsync(db => db.OutboxMessages.SingleAsync(m => m.Type == "AttendanceMarked"));
        waiting.ProcessedAt.ShouldNotBeNull();
        waiting.Error.ShouldBeNull();
    }

    [Fact]
    public async Task Second_start_after_the_upgrade_changes_nothing()
    {
        await using var app = await SqliteApp.StartAsync();
        await app.MemberAsync("Олена Шевчук", "+380501112233", withMembership: false);

        await using (var scope = app.NewScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        }

        app.Log.Entries.Select(e => e.Message).ShouldNotContain(m => m.Contains("Заповнено ключі пошуку", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Renamed_member_gets_a_new_search_key()
    {
        await using var app = await SqliteApp.StartAsync();
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233", withMembership: false);

        await using (var scope = app.NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
            var member = await db.Members.SingleAsync(m => m.Id == olena);
            member.ChangeContacts(PersonName.Create("Олена Коваль").Value, PhoneNumber.Create("+380501112233").Value);
            await db.SaveChangesAsync();
        }

        var found = await app.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers("КОВАЛЬ"));
        found.Value.Select(m => m.Name).ShouldBe(["Олена Коваль"]);
    }
}

/// <summary>Пошук у SQL і еталонний обробник у пам'яті мають однаковий контракт (лекція 7, розділ 7.13).</summary>
public sealed class MemberSearchContractTests
{
    [Theory]
    [InlineData("")]
    [InlineData("олена")]
    [InlineData("ОЛЕНА")]
    [InlineData("ігор")]
    [InlineData("ї")]
    [InlineData("мар'яна")]
    [InlineData("050")]
    [InlineData("+38067")]
    [InlineData("067 123")]
    [InlineData("нікого")]
    public async Task Sql_search_and_reference_handler_find_the_same_members(string term)
    {
        await using var app = await SqliteApp.StartAsync();
        await app.MemberAsync("Олена Шевчук", "+380501112233", withMembership: false);
        await app.MemberAsync("Ігор Мельник", "+380671234567", withMembership: false);
        await app.MemberAsync("Мар’яна Їжак", "+380931234567", withMembership: false);
        await app.MemberAsync("Olena Smith", "+380661234567", withMembership: false);

        var query = new SearchMembers(term);
        await using var scope = app.NewScope();
        var reference = await ActivatorUtilities.CreateInstance<SearchMembersHandler>(scope.ServiceProvider).HandleAsync(query);
        var sql = await app.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(query);

        sql.Value.ShouldBe(reference.Value);
    }

    [Fact]
    public async Task Cyrillic_case_is_ignored_in_sql()
    {
        await using var app = await SqliteApp.StartAsync();
        await app.MemberAsync("Олена Шевчук", "+380501112233", withMembership: false);
        await app.MemberAsync("Мар’яна Їжак", "+380931234567", withMembership: false);

        var olena = await app.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers("олена"));
        var maryana = await app.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers("мар'яна їж"));

        olena.Value.Select(m => m.Name).ShouldBe(["Олена Шевчук"]);
        maryana.Value.Select(m => m.Name).ShouldBe(["Мар’яна Їжак"]);
    }

    [Fact]
    public async Task Member_list_follows_the_ukrainian_alphabet()
    {
        await using var app = await SqliteApp.StartAsync();
        foreach (var (name, phone) in new[]
        {
            ("Ігор Мельник", "+380671234567"),
            ("Андрій Савчук", "+380671234568"),
            ("Ґанна Гнатюк", "+380671234569"),
            ("Яна Бойко", "+380671234570"),
            ("Євген Іваненко", "+380671234571"),
            ("Гліб Ткаченко", "+380671234572"),
        })
        {
            await app.MemberAsync(name, phone, withMembership: false);
        }

        var list = await app.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers(null));

        // У кодах Unicode «Є» та «І» стоять перед «А», а «Ґ» — після «я».
        list.Value.Select(m => m.Name).ShouldBe(
            ["Андрій Савчук", "Гліб Ткаченко", "Ґанна Гнатюк", "Євген Іваненко", "Ігор Мельник", "Яна Бойко"]);
    }

    [Fact]
    public async Task Search_reads_only_matching_rows_from_the_database()
    {
        await using var app = await SqliteApp.StartAsync();

        var sql = await app.ReadAsync(db => Task.FromResult(db.Members
            .Where(m => EF.Property<string>(m, MemberSearchKey.PropertyName).Contains("олена"))
            .ToQueryString()));

        sql.ShouldContain("instr(");
    }
}
