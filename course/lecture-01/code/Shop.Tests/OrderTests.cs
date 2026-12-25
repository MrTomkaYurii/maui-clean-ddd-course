using Shop.Anemic;
using Shop.Sales;

namespace Shop.Tests;

public class OrderTests
{
    private static readonly DateTimeOffset Now = new(2027, 2, 1, 12, 0, 0, TimeSpan.FromHours(2));
    private static readonly ProductId Kettle = new(Guid.NewGuid());
    private static readonly ProductId Cup = new(Guid.NewGuid());

    private static Order Draft() => new(new OrderId(Guid.NewGuid()), new CustomerId(Guid.NewGuid()));

    [Fact]
    public void Anemic_order_accepts_nonsense()
    {
        var order = new AnemicOrder { Total = 900m, Status = "Placed" };
        order.Lines.Add(new AnemicLine { Product = "Чайник", Price = 900m, Quantity = 1 });
        order.Lines.Add(new AnemicLine { Product = "Чашка", Price = 150m, Quantity = -2 });

        order.Total.ShouldBe(900m);
        order.Lines.Sum(l => l.Price * l.Quantity).ShouldBe(600m);
    }

    [Fact]
    public void Total_is_the_sum_of_lines()
    {
        var order = Draft();
        order.Add(Kettle, Money.Uah(900), 1);
        order.Add(Cup, Money.Uah(150), 2);
        order.Total.ShouldBe(Money.Uah(1_200));
    }

    [Fact]
    public void Same_product_joins_one_line()
    {
        var order = Draft();
        order.Add(Cup, Money.Uah(150), 1);
        order.Add(Cup, Money.Uah(150), 2);
        order.Lines.ShouldHaveSingleItem().Quantity.ShouldBe(3);
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(21, false)]
    public void Total_never_exceeds_the_limit(int kettles, bool accepted) =>
        Draft().Add(Kettle, Money.Uah(1_000), kettles).IsSuccess.ShouldBe(accepted);

    [Fact]
    public void Empty_order_cannot_be_placed()
    {
        var order = Draft();
        order.Place(Now).Error.ShouldBe(OrderErrors.Empty);
        order.Events.ShouldBeEmpty();
    }

    [Fact]
    public void Placed_order_does_not_change_and_tells_about_itself()
    {
        var order = Draft();
        order.Add(Kettle, Money.Uah(900), 1);
        order.Place(Now).IsSuccess.ShouldBeTrue();
        order.Add(Cup, Money.Uah(150), 1).Error.ShouldBe(OrderErrors.NotDraft);
        order.Events.ShouldHaveSingleItem()
            .ShouldBe(new OrderPlaced(order.Id, order.Customer, Money.Uah(900), Now));
    }

    [Fact]
    public void Shipped_order_cannot_be_cancelled()
    {
        var order = Draft();
        order.Add(Kettle, Money.Uah(900), 1);
        order.Ship().Error.ShouldBe(OrderErrors.NotPlaced);
        order.Place(Now);
        order.Ship();
        order.Cancel(Now).Error.ShouldBe(OrderErrors.AlreadyShipped);
    }

    [Fact]
    public void Money_is_equal_by_value_and_keeps_currency()
    {
        Money.Uah(100).ShouldBe(Money.Uah(100));
        (Money.Uah(100) == new Money(100, "EUR")).ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => Money.Uah(100).Add(new Money(1, "EUR")));
        Should.Throw<ArgumentOutOfRangeException>(() => Money.Uah(-1));
    }

    [Theory]
    [InlineData(" Olena@Mail.UA ", "olena@mail.ua")]
    [InlineData("olena", null)]
    [InlineData("@mail.ua", null)]
    [InlineData(null, null)]
    public void Email_is_normalised_or_refused(string? text, string? expected)
    {
        var email = Email.Create(text);
        email.IsSuccess.ShouldBe(expected is not null);
        if (expected is not null) email.Value.Value.ShouldBe(expected);
        else Should.Throw<InvalidOperationException>(() => email.Value);
    }

    [Theory]
    [InlineData(1, 1.5, "Чернівці", 50)]
    [InlineData(1, 4.2, "Львів", 110)]
    [InlineData(2, 4.2, "Львів", 0)]
    public void Delivery_price(int kettles, double weight, string city, int expected)
    {
        var order = Draft();
        order.Add(Kettle, Money.Uah(900), kettles);
        DeliveryPrice.For(order, new Parcel((decimal)weight, city), "Чернівці").ShouldBe(Money.Uah(expected));
    }

    [Fact]
    public void Repeated_event_gives_points_once()
    {
        var placed = new OrderPlaced(new OrderId(Guid.NewGuid()), new CustomerId(Guid.NewGuid()), Money.Uah(900), Now);
        var points = new Points();
        points.When(placed);
        points.When(placed);
        points.Balance.ShouldBe(9);
    }
}
