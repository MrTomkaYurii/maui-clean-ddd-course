using NetArchTest.Rules;
using Shop.Application;
using Shop.Domain;
using Shop.Infrastructure;
using Shop.Solid;

namespace Shop.Tests;

public sealed class ShopTests
{
    private static readonly OrderLine[] Cart = [new("супник", 1500, 1), new("чашка", 180, 4)];

    [Fact]
    public async Task Paid_order_is_saved_once_and_can_be_read()
    {
        var store = new InMemoryOrders();
        var handler = new PlaceOrderHandler(store, new SandboxPayments(), store);

        var result = await handler.HandleAsync(new PlaceOrder("Ганна", "tok", Cart));

        store.Saves.ShouldBe(1);
        (await store.FindAsync(result.Value))!.Total.ShouldBe(2109);
    }

    [Fact]
    public async Task Refused_payment_saves_nothing()
    {
        var store = new InMemoryOrders();
        var handler = new PlaceOrderHandler(store, new SandboxPayments(), store);

        var result = await handler.HandleAsync(new PlaceOrder("Софія", "empty", Cart));

        result.Refusal.ShouldBe(PlaceOrderHandler.PaymentRefused);
        store.Saves.ShouldBe(0);
    }

    [Theory]
    [InlineData(typeof(Cart), true)]
    [InlineData(typeof(SmallCart), false)]
    public void Third_item_is_still_in_the_cart(Type type, bool keepsPromise)
    {
        var cart = (ICart)Activator.CreateInstance(type)!;
        foreach (var item in new[] { "супник", "чашка", "таця" }) cart.Put(item);

        cart.Items.Contains("таця").ShouldBe(keepsPromise);
    }

    [Theory]
    [InlineData("Shop.Domain", "Shop.Application")]
    [InlineData("Shop.Domain", "Shop.Infrastructure")]
    [InlineData("Shop.Application", "Shop.Infrastructure")]
    public void Inner_circle_does_not_know_the_outer(string inner, string outer) =>
        Types.InAssembly(typeof(Order).Assembly).That().ResideInNamespace(inner)
            .ShouldNot().HaveDependencyOn(outer).GetResult().IsSuccessful.ShouldBeTrue();
}
