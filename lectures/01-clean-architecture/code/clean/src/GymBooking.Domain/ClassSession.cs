namespace GymBooking.Domain;

/// <summary>Заняття в розкладі. Поки що прості дані; у лекції 3 правила переїдуть усередину класу.</summary>
public class ClassSession
{
    public long Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public int Capacity { get; set; }
    public List<string> Members { get; set; } = [];
}
