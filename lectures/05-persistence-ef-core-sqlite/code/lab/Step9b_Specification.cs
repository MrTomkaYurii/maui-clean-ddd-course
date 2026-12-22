using System.Linq.Expressions;

namespace StorageLab;

/// <summary>Навчальна специфікація: заняття починається не пізніше вказаного моменту.</summary>
public sealed class SessionStartsBefore(DateTimeOffset moment) : Specification<ClassSession>
{
    public override Expression<Func<ClassSession, bool>> ToExpression() =>
        session => session.Slot.Start < moment;
}

public static class Step9b
{
    public static async Task RunAsync(TextWriter console)
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        await app.SessionAsync(10, LabApp.Monday8.AddHours(1), "Йога");
        await app.SessionAsync(10, LabApp.Monday8.AddHours(4), "Пілатес");
        await app.SessionAsync(10, LabApp.Monday8.AddHours(11), "Стретчинг");
        app.Clock.SetTo(LabApp.Monday8.AddHours(2));               // 10:00, йога вже почалася

        var open = new SessionOpenForBooking(app.Clock.GetUtcNow());
        var openBeforeLunch = open.And(new SessionStartsBefore(LabApp.Monday8.AddHours(6)));

        console.WriteLine("== Дерево виразу");
        console.WriteLine(open.ToExpression());

        console.WriteLine("\n== Та сама умова в пам'яті");
        var all = await app.ReadAsync(db => db.ClassSessions.OrderBy(s => s.Slot.Start).ToListAsync());
        foreach (var session in all)
        {
            console.WriteLine($"{session.Title.Value,-10} відкрите: {open.IsSatisfiedBy(session),-5}  відкрите до обіду: {openBeforeLunch.IsSatisfiedBy(session)}");
        }

        console.WriteLine("\n== Та сама умова в SQL");
        app.TakeSql();
        var titles = await app.ReadAsync(db =>
            db.ClassSessions.Where(openBeforeLunch.ToExpression()).Select(s => s.Title).ToListAsync());
        console.WriteLine(app.TakeSql()[^1]);
        console.WriteLine("Знайдено: " + string.Join(", ", titles.Select(t => t.Value)));

        console.WriteLine("\n== Склеїли тіла, не замінивши параметр");
        console.WriteLine(await NaiveAndAsync(app));

        console.WriteLine("\n== Імена за переліком ідентифікаторів");
        MemberId[] ids = [await app.MemberAsync("Олена Шевчук", 1), await app.MemberAsync("Ігор Мельник", 2)];
        app.TakeSql();
        await app.ReadAsync(db => db.Members.Where(m => ids.Contains(m.Id)).Select(m => m.Name).ToListAsync());
        console.WriteLine(app.TakeSql()[^1]);
    }

    /// <summary>Помилкове «і»: у дереві два різні параметри session.</summary>
    public static async Task<string> NaiveAndAsync(LabApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var left = new SessionOpenForBooking(app.Clock.GetUtcNow()).ToExpression();
        var right = new SessionStartsBefore(LabApp.Monday8.AddHours(6)).ToExpression();
        var glued = Expression.Lambda<Func<ClassSession, bool>>(
            Expression.AndAlso(left.Body, right.Body), left.Parameters[0]);
        try
        {
            await app.ReadAsync(db => db.ClassSessions.Where(glued).ToListAsync());
            return "працює";
        }
        catch (InvalidOperationException ex)
        {
            return $"{ex.GetType().Name}: {ex.Message.Split(". Either")[0].ReplaceLineEndings(" ")}";
        }
    }
}
