using Microsoft.Extensions.DependencyInjection;

namespace Shop.Mediation;

/// <summary>Повідомлення, на яке чекають відповідь TResponse.</summary>
public interface IRequest<TResponse>;

public interface IHandler<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken ct);
}

public delegate Task<TResponse> Next<TResponse>();

/// <summary>Ланка конвеєра: стоїть на шляху кожного повідомлення.</summary>
public interface IBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, Next<TResponse> next, CancellationToken ct);
}

/// <summary>Посередник: знайти обробник, обгорнути його ланками, викликати.</summary>
public sealed class TinyMediator(IServiceProvider services)
{
    public Task<TResponse> SendAsync<TRequest, TResponse>(
        TRequest request, CancellationToken ct = default)
        where TRequest : IRequest<TResponse>
    {
        var handler = services.GetRequiredService<IHandler<TRequest, TResponse>>();
        Next<TResponse> pipeline = () => handler.HandleAsync(request, ct);

        // Обгортаємо зсередини назовні, тому перша зареєстрована ланка опиниться зовні.
        foreach (var behavior in services.GetServices<IBehavior<TRequest, TResponse>>().Reverse())
        {
            var inner = pipeline;
            pipeline = () => behavior.HandleAsync(request, inner, ct);
        }

        return pipeline();
    }
}
