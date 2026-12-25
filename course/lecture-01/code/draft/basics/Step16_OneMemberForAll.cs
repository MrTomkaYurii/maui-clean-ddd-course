namespace Basics.Step16;

/// <summary>Один клас на всі потреби студії. Кожне поле комусь було потрібне.</summary>
public class Member
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";

    // Для каси.
    public string PlanName { get; set; } = "";
    public DateOnly ValidTo { get; set; }
    public int VisitsLeft { get; set; }
    public bool IsFrozen { get; set; }

    // Для розкладу.
    public bool IsInWaitlist { get; set; }     // на яке саме заняття?
    public bool WasLateCancelled { get; set; } // коли? скільки разів?
    public int NoShowCount { get; set; }

    // Для нагадувань.
    public int RemindHoursBefore { get; set; }
    public string PreferredLanguage { get; set; } = "";

    /// <summary>Чи активний клієнт? Каса і розклад відповіли б по-різному.</summary>
    public bool IsActive => !IsFrozen && VisitsLeft > 0 && !WasLateCancelled;
}
