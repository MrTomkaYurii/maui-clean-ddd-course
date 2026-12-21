namespace GymBooking.Domain.Scheduling;

// Ідентифікатори контексту Розклад. Кожен — окремий тип, тому компілятор не дасть
// передати ідентифікатор зали туди, де очікують ідентифікатор тренера.
// Guid версії 7 впорядкований за часом створення, що зручно для індексів SQLite.

public readonly record struct ClassSessionId(Guid Value)
{
    public static ClassSessionId New() => new(Guid.CreateVersion7());
}

public readonly record struct BookingId(Guid Value)
{
    public static BookingId New() => new(Guid.CreateVersion7());
}

public readonly record struct WaitlistEntryId(Guid Value)
{
    public static WaitlistEntryId New() => new(Guid.CreateVersion7());
}

public readonly record struct TrainerId(Guid Value)
{
    public static TrainerId New() => new(Guid.CreateVersion7());
}

public readonly record struct HallId(Guid Value)
{
    public static HallId New() => new(Guid.CreateVersion7());
}
