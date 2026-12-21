using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Два адміністратори на двох планшетах: кожна область — окремий DbContext зі своєю копією агрегата.
/// Тест відтворює гонку, яку фейки в пам'яті показати не могли (лекція 4, таблиця 4.30).
/// </summary>
public class ConcurrencyTests
{
    [Fact]
    public async Task Two_admins_booking_the_last_place_get_a_conflict_instead_of_overbooking()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18, capacity: 1);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");
        var ihor = await app.MemberAsync("Ігор Мельник", "+380671234567");

        await using var first = app.NewScope();
        await using var second = app.NewScope();
        var firstCopy = await LoadAsync(first, session);
        var secondCopy = await LoadAsync(second, session);

        // Обидві копії бачать одне вільне місце, тож домен в обох випадках дозволяє запис.
        firstCopy.Book(olena, app.Clock.GetUtcNow()).IsSuccess.ShouldBeTrue();
        secondCopy.Book(ihor, app.Clock.GetUtcNow()).IsSuccess.ShouldBeTrue();

        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        var conflict = await Should.ThrowAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());

        conflict.InnerException.ShouldBeOfType<DbUpdateConcurrencyException>();
        var saved = await app.ReadAsync(db => db.Set<Booking>().ToListAsync());
        saved.ShouldHaveSingleItem().MemberId.ShouldBe(olena);
    }

    [Fact]
    public async Task Every_change_inside_the_aggregate_raises_its_version()
    {
        await using var app = await SqliteApp.StartAsync();
        var session = await app.SessionAsync(await app.StudioAsync(), SqliteApp.Tuesday18);
        var olena = await app.MemberAsync("Олена Шевчук", "+380501112233");

        var before = await VersionAsync(app, session);
        await app.BookAsync(session, olena);
        var after = await VersionAsync(app, session);

        // Запис додав рядок лише в таблицю Bookings, але версію отримує корінь.
        after.ShouldBe(before + 1);
    }

    [Fact]
    public async Task Same_phone_registered_twice_in_parallel_is_stopped_by_the_unique_index()
    {
        await using var app = await SqliteApp.StartAsync();
        var phone = PhoneNumber.Create("+380501112233").Value;

        // Обидва сценарії вже перевірили, що телефон вільний, і тепер зберігають.
        await using var first = app.NewScope();
        await using var second = app.NewScope();
        Register(first, "Олена Шевчук", phone, app.Clock);
        Register(second, "Олена Шевчук-Коваль", phone, app.Clock);
        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();

        await Should.ThrowAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());
        (await app.ReadAsync(db => db.Members.CountAsync())).ShouldBe(1);
    }

    [Fact]
    public async Task Sequential_registration_with_the_same_phone_is_still_a_business_error()
    {
        await using var app = await SqliteApp.StartAsync();
        await app.MemberAsync("Олена Шевчук", "+380501112233", withMembership: false);

        var second = await app.SendAsync<RegisterMember, Domain.SharedKernel.MemberId>(
            new RegisterMember("Інша Олена", "+380501112233"));

        // Перевірка в сценарії спрацьовує першою і повертає зрозумілу помилку, а не виняток бази.
        second.IsFailure.ShouldBeTrue();
        second.Error.Code.ShouldBe("BR-13");
    }

    private static async Task<ClassSession> LoadAsync(AsyncServiceScope scope, ClassSessionId id) =>
        (await scope.ServiceProvider.GetRequiredService<IClassSessionRepository>().GetByIdAsync(id)).ShouldNotBeNull();

    private static void Register(AsyncServiceScope scope, string name, PhoneNumber phone, TimeProvider clock) =>
        scope.ServiceProvider.GetRequiredService<IMemberRepository>()
            .Add(Member.Register(PersonName.Create(name).Value, phone, clock.GetUtcNow()));

    private static Task<int> VersionAsync(SqliteApp app, ClassSessionId id) =>
        app.ReadAsync(db => db.ClassSessions
            .Where(s => s.Id == id)
            .Select(s => EF.Property<int>(s, GymBookingDbContext.VersionProperty))
            .SingleAsync());
}
