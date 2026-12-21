namespace StorageLab;

/// <summary>Навчальний клас: лише прості типи, щоб побачити шлях до файлу без жодних перешкод.</summary>
public sealed class Room
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public int MaxCapacity { get; set; }
}

public sealed class FirstContext(DbContextOptions<FirstContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();
}

public static class Step1
{
    public static void Run(TextWriter console)
    {
        using var file = new TempDatabase();
        var options = file.Options<FirstContext>(sql => console.WriteLine(sql + "\n"));

        using (var db = new FirstContext(options))
        {
            db.Database.EnsureCreated();
            db.Rooms.Add(new Room { Id = Guid.CreateVersion7(), Name = "Мала зала", MaxCapacity = 12 });
            console.WriteLine("-- Add викликано, команд до бази ще немає\n");
            db.SaveChanges();
        }

        using (var db = new FirstContext(options))   // новий контекст: наче застосунок перезапустили
        {
            var room = db.Rooms.Single(r => r.MaxCapacity >= 10);
            console.WriteLine($"Прочитано: {room.Name}, місць {room.MaxCapacity}");
        }
    }
}
