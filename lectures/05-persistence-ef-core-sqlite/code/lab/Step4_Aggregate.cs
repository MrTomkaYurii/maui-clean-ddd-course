namespace StorageLab;

public static class Step4
{
    public static async Task RunAsync(TextWriter console)
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        var session = await app.SessionAsync(capacity: 1);
        var olena = await app.MemberAsync("Олена Шевчук", 1);
        var ihor = await app.MemberAsync("Ігор Мельник", 2);
        var marta = await app.MemberAsync("Марта Бойко", 3);
        await app.BookAsync(session, olena);
        await app.BookAsync(session, ihor);
        await app.BookAsync(session, marta);

        await using (var scope = app.NewScope())
        {
            var db = Db(scope);
            console.WriteLine("Рядки трьох таблиць:");
            foreach (var line in await db.Database.SqlQueryRaw<string>(
                """
                SELECT 'ClassSessions   ' || substr(Id, 25) || '  Capacity=' || Capacity || '  Version=' || Version AS Value FROM ClassSessions
                UNION ALL
                SELECT 'Bookings        ' || substr(b.Id, 25) || '  ' || m.Name || ', ' || b.Status || ', заняття ' || substr(b.ClassSessionId, 25)
                FROM Bookings b JOIN Members m ON m.Id = b.MemberId
                UNION ALL
                SELECT 'WaitlistEntries ' || substr(w.Id, 25) || '  ' || m.Name || ', Position=' || w.Position || ', заняття ' || substr(w.ClassSessionId, 25)
                FROM WaitlistEntries w JOIN Members m ON m.Id = w.MemberId
                """).ToListAsync())
            {
                console.WriteLine("  " + line);
            }
        }

        console.WriteLine();
        console.WriteLine("Без Include:       " + await TryToBookTheSecondAsync(app, db => db.ClassSessions));
        console.WriteLine("З Include:         " + await TryToBookTheSecondAsync(app, db =>
            db.ClassSessions.Include(s => s.Bookings).Include(s => s.Waitlist)));
    }

    /// <summary>Місце одне і зайняте. Правильна відповідь агрегата: лист очікування.</summary>
    public static async Task<string> TryToBookTheSecondAsync(
        LabApp app, Func<GymBooking.Infrastructure.Persistence.GymBookingDbContext, IQueryable<ClassSession>> query)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(query);
        await using var scope = app.NewScope();
        var session = await query(Db(scope)).SingleAsync();
        var seen = $"агрегат бачить записів {session.Bookings.Count}, у черзі {session.Waitlist.Count}";
        var outcome = session.Book(MemberId.New(), app.Clock.GetUtcNow()).Value;
        return $"{seen}, відповідь {outcome.GetType().Name}";
    }

    private static GymBooking.Infrastructure.Persistence.GymBookingDbContext Db(
        Microsoft.Extensions.DependencyInjection.AsyncServiceScope scope) =>
        Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
            .GetRequiredService<GymBooking.Infrastructure.Persistence.GymBookingDbContext>(scope.ServiceProvider);
}
