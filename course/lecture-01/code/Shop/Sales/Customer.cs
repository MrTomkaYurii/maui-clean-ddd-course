using Shop.Common;

namespace Shop.Sales;

public sealed class Customer(CustomerId id, string name, Email email) : Entity<CustomerId>(id)
{
    public string Name { get; private set; } = name;
    public Email Email { get; private set; } = email;

    public void ChangeContacts(string name, Email email)
    {
        Name = name;
        Email = email;
    }
}
