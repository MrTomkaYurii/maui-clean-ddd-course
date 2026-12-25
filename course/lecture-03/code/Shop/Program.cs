using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application;
using Shop.Demos;
using Shop.Domain;
using Shop.Infrastructure;
using Shop.Mediation;

Console.OutputEncoding = Encoding.UTF8;
var demos = new Dictionary<string, Func<Task>>
{
    ["order"] = OrderAsync,
    ["lifetimes"] = () => { Lifetimes.Run(); return Task.CompletedTask; },
    ["captive"] = () => { Lifetimes.Captive(); return Task.CompletedTask; },
    ["pipeline"] = PipelineAsync,
    ["mediatr"] = WithMediatR.RunAsync,
    ["outbox"] = () => { Outbox.Run(); return Task.CompletedTask; },
};
foreach (var name in args is ["all"] or [] ? demos.Keys.ToArray() : args)
{
    Console.WriteLine($"== {name}");
    await demos[name]();
}

static async Task OrderAsync()
{
    // Корінь композиції: єдине місце, яке знає, хто стоїть за інтерфейсами.
    var services = new ServiceCollection();
    services.AddSingleton<InMemoryOrders>();
    services.AddSingleton<IOrders>(sp => sp.GetRequiredService<InMemoryOrders>());
    services.AddSingleton<IUnitOfWork>(sp => sp.GetRequiredService<InMemoryOrders>());
    services.AddSingleton<IPayments, SandboxPayments>();
    services.AddScoped<PlaceOrderHandler>();
    services.AddScoped<GetOrderHandler>();
    await using var root = services.BuildServiceProvider();

    using var scope = root.CreateScope();
    var place = scope.ServiceProvider.GetRequiredService<PlaceOrderHandler>();
    var get = scope.ServiceProvider.GetRequiredService<GetOrderHandler>();

    OrderLine[] cart = [new("супник", 1500, 1), new("чашка", 180, 4)];
    var placed = await place.HandleAsync(new PlaceOrder("Ганна", "tok-1", cart));
    var view = (await get.HandleAsync(new GetOrder(placed.Value)))!;
    Console.WriteLine($"{view.Customer}: {view.Pieces} речей на {view.Total} грн");
    Console.WriteLine((await place.HandleAsync(new PlaceOrder("Петро", "tok-2", []))).Refusal);
    Console.WriteLine((await place.HandleAsync(new PlaceOrder("Софія", "empty", cart))).Refusal);
}

static async Task PipelineAsync()
{
    var log = new List<string>();
    var services = new ServiceCollection();
    services.AddSingleton<ICollection<string>>(log);
    services.AddSingleton<IHandler<AskCallback, string>, AskCallbackHandler>();
    services.AddSingleton<IRule<AskCallback>, AskCallbackRule>();
    services.AddSingleton<IBehavior<AskCallback, string>, LogBehavior<AskCallback, string>>();
    services.AddSingleton<IBehavior<AskCallback, string>, ValidationBehavior<AskCallback>>();
    services.AddSingleton<TinyMediator>();
    await using var root = services.BuildServiceProvider();
    var mediator = root.GetRequiredService<TinyMediator>();

    await mediator.SendAsync<AskCallback, string>(new AskCallback("Ганна", "0501112233"));
    await mediator.SendAsync<AskCallback, string>(new AskCallback("", ""));
    log.ForEach(Console.WriteLine);
}
