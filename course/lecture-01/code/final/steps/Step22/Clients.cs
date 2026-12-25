namespace GymBooking.Steps.Step22;

/// <summary>Клієнт, якого порівнюють за всіма полями: так робить record.</summary>
public record ClientByFields(string Name, string Phone);

/// <summary>Клієнт, якого порівнюють за посиланням: так робить звичайний клас.</summary>
public class ClientByReference(Guid id, string name)
{
    public Guid Id { get; } = id;

    public string Name { get; set; } = name;
}

/// <summary>Клієнт як сутність: рівність дає базовий клас.</summary>
public class Client(MemberId id, string name, string phone) : Entity<MemberId>(id)
{
    public string Name { get; private set; } = name;

    public string Phone { get; private set; } = phone;

    public void ChangePhone(string phone) => Phone = phone;
}
