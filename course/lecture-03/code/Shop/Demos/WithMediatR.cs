using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Demos;

public sealed record AskPrice(string Product) : IRequest<decimal>;

public sealed class AskPriceHandler : IRequestHandler<AskPrice, decimal>
{
    public Task<decimal> Handle(AskPrice request, CancellationToken cancellationToken) =>
        Task.FromResult(request.Product == "чашка" ? 180m : 0m);
}

public sealed record PriceChanged(string Product, decimal Price) : INotification;

public sealed class TellSite : INotificationHandler<PriceChanged>
{
    public Task Handle(PriceChanged n, CancellationToken cancellationToken)
    {
        Console.WriteLine($"сайт: {n.Product} тепер {n.Price} грн");
        return Task.CompletedTask;
    }
}

public sealed class TellManager : INotificationHandler<PriceChanged>
{
    public Task Handle(PriceChanged n, CancellationToken cancellationToken)
    {
        Console.WriteLine($"менеджер: перевірте цінник «{n.Product}»");
        return Task.CompletedTask;
    }
}

public static class WithMediatR
{
    public static async Task RunAsync()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddMediatR(c => c.RegisterServicesFromAssemblyContaining<AskPrice>());
        await using var root = services.BuildServiceProvider();
        var mediator = root.GetRequiredService<IMediator>();

        // один обробник, одна відповідь
        Console.WriteLine($"ціна: {await mediator.Send(new AskPrice("чашка"))}");
        // скільки слухачів, стільки реакцій
        await mediator.Publish(new PriceChanged("чашка", 199));
    }
}
