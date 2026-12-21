using GymBooking.Domain.Membership.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>
/// Клієнт студії. Ідентифікатор — <see cref="MemberId"/> зі спільного ядра, тому Розклад
/// може посилатися на клієнта, нічого не знаючи про його ім'я і телефон.
/// Унікальність телефону (BR-13) охоплює всіх клієнтів і перевіряється в сценарії реєстрації.
/// </summary>
public sealed class Member : AggregateRoot<MemberId>
{
    private Member(MemberId id, PersonName name, PhoneNumber phone, DateTimeOffset registeredAt) : base(id)
    {
        Name = name;
        Phone = phone;
        RegisteredAt = registeredAt;
    }

    public PersonName Name { get; private set; }

    public PhoneNumber Phone { get; private set; }

    public DateTimeOffset RegisteredAt { get; }

    public static Member Register(PersonName name, PhoneNumber phone, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(phone);
        var member = new Member(MemberId.New(), name, phone, now);
        member.Raise(new MemberRegistered(member.Id, name.Value, now));
        return member;
    }

    public void ChangeContacts(PersonName name, PhoneNumber phone)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(phone);
        Name = name;
        Phone = phone;
    }
}
