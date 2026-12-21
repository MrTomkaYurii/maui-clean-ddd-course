namespace GymBooking.Domain;

/// <summary>Заняття в розкладі. Поки що це прості дані; правила зберуться всередині класу в лекції 3.</summary>
public class ClassSession
{
    public long Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public int Capacity { get; set; }
    public List<string> Members { get; set; } = [];
}
