using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence.Repositories;

/// <summary>
/// Репозиторій агрегата «Заняття». Завантажує агрегат цілком: корінь, усі записи
/// і лист очікування у порядку черги. Агрегат без дочірніх об'єктів був би неповним,
/// і його інваріанти перевірялися б на половині даних (типова проблема 2 лекції 5).
/// </summary>
internal sealed class EfClassSessionRepository(GymBookingDbContext db) : IClassSessionRepository
{
    public Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken = default) =>
        WholeAggregates().SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ClassSession>> ListStartingBetweenAsync(
        DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken = default) =>
        await WholeAggregates()
            .Where(s => s.Slot.Start >= fromInclusive && s.Slot.Start < toExclusive)
            .OrderBy(s => s.Slot.Start)
            .ToListAsync(cancellationToken);

    public void Add(ClassSession session) => db.ClassSessions.Add(session);

    /// <summary>
    /// Межа агрегата в запиті: Include для обох колекцій. AsSplitQuery виконує три прості SELECT
    /// замість одного з декартовим добутком записів на лист очікування.
    /// </summary>
    private IQueryable<ClassSession> WholeAggregates() =>
        db.ClassSessions
            .Include(s => s.Bookings)
            .Include(s => s.Waitlist.OrderBy(w => EF.Property<int>(w, ClassSessionConfiguration.WaitlistPosition)))
            .AsSplitQuery();
}

internal sealed class EfTrainerRepository(GymBookingDbContext db) : ITrainerRepository
{
    public Task<Trainer?> GetByIdAsync(TrainerId id, CancellationToken cancellationToken = default) =>
        db.Trainers.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Trainer>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Trainers.ToListAsync(cancellationToken);

    public void Add(Trainer trainer) => db.Trainers.Add(trainer);
}

internal sealed class EfHallRepository(GymBookingDbContext db) : IHallRepository
{
    public Task<Hall?> GetByIdAsync(HallId id, CancellationToken cancellationToken = default) =>
        db.Halls.SingleOrDefaultAsync(h => h.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Hall>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Halls.ToListAsync(cancellationToken);

    public void Add(Hall hall) => db.Halls.Add(hall);
}
