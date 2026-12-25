using Shop.Sales;
using Shop.Warehouse;

namespace Shop.Tests;

public class BoundaryTests
{
    private sealed class FakeWms(WmsItem? item) : IWmsClient
    {
        public WmsItem? GetItem(string code) => item;
    }

    [Theory]
    [InlineData(12, 10, "A", 2, true)]
    [InlineData(12, 10, "A", 3, false)]
    [InlineData(12, 0, "B", 1, false)]
    public void Translator_answers_in_sales_language(int total, int reserved, string status, int wanted, bool expected) =>
        new WarehouseTranslator(new FakeWms(new WmsItem(total, reserved, status)))
            .IsAvailable(new ProductId(Guid.NewGuid()), wanted).ShouldBe(expected);

    [Fact]
    public void Unknown_product_is_not_available() =>
        new WarehouseTranslator(new FakeWms(null)).IsAvailable(new ProductId(Guid.NewGuid()), 1).ShouldBeFalse();

    [Fact]
    public void Customer_stays_the_same_after_changes()
    {
        var id = new CustomerId(Guid.NewGuid());
        var email = Email.Create("olena@mail.ua").Value;
        var january = new Customer(id, "Олена Коваль", email);
        var june = new Customer(id, "Олена Шевчук", Email.Create("shevchuk@mail.ua").Value);
        var namesake = new Customer(new CustomerId(Guid.NewGuid()), "Олена Коваль", email);

        june.ShouldBe(january);
        namesake.ShouldNotBe(january);
    }
}
