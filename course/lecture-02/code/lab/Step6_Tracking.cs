using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace StorageLab;

public static class Step6
{
    public static async Task RunAsync(TextWriter console)
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        var id = await app.SessionAsync(capacity: 1);
        var olena = await app.MemberAsync("Олена Шевчук", 1);
        var ihor = await app.MemberAsync("Ігор Мельник", 2);
        var marta = await app.MemberAsync("Марта Бойко", 3);
        await app.BookAsync(id, olena);
        await app.BookAsync(id, ihor);
        await app.BookAsync(id, marta);
        var names = new Dictionary<MemberId, string> { [olena] = "Олена", [ihor] = "Ігор", [marta] = "Марта" };

        await using (var scope = app.NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
            var session = (await scope.ServiceProvider.GetRequiredService<IClassSessionRepository>().GetByIdAsync(id))!;
            Print(console, db, names, "1. Після завантаження");

            session.CancelBooking(olena, app.Clock.GetUtcNow());
            db.ChangeTracker.DetectChanges();
            Print(console, db, names, "2. Після session.CancelBooking(олена) і DetectChanges");

            app.TakeSql();
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
            Print(console, db, names, "3. Після IUnitOfWork.SaveChangesAsync");
            console.WriteLine("Команди збереження:\n\n" + string.Join("\n\n", app.TakeSql().Select(c => c.TrimEnd(';') + ";")));
        }

        console.WriteLine("\nКонтекст, який живе довго:");
        await using var kiosk = app.NewScope();
        var longLived = kiosk.ServiceProvider.GetRequiredService<GymBookingDbContext>();
        var before = await longLived.ClassSessions.SingleAsync();
        await app.ReadAsync(db => db.Database.ExecuteSqlRawAsync("UPDATE ClassSessions SET Title = 'Йога для початківців'"));
        var after = await longLived.ClassSessions.SingleAsync();
        var fresh = await app.ReadAsync(db => db.ClassSessions.SingleAsync());
        console.WriteLine($"  до зміни в базі:                     {before.Title}");
        console.WriteLine($"  повторний запит, той самий контекст: {after.Title} (той самий об'єкт: {ReferenceEquals(before, after)})");
        console.WriteLine($"  новий контекст:                      {fresh.Title}");
    }

    private static void Print(TextWriter console, GymBookingDbContext db, Dictionary<MemberId, string> names, string title)
    {
        console.WriteLine(title);
        foreach (var entry in db.ChangeTracker.Entries().Where(e => e.Entity is ClassSession or Booking or WaitlistEntry))
        {
            var who = entry.Entity switch
            {
                Booking b => names[b.MemberId],
                WaitlistEntry w => names[w.MemberId],
                _ => "йога",
            };
            var changed = entry.State == EntityState.Modified
                ? "  змінено: " + string.Join(", ", entry.Properties.Where(p => p.IsModified).Select(p => p.Metadata.Name))
                : "";
            console.WriteLine($"  {entry.Metadata.ClrType.Name,-14} {who,-6} {entry.State}{changed}");
        }

        console.WriteLine();
    }
}
