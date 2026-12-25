namespace Shop.Mediation;

/// <summary>Журнал: пише до і після, тому бачить і відхилене.</summary>
public sealed class LogBehavior<TRequest, TResponse>(ICollection<string> log)
    : IBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> HandleAsync(
        TRequest request, Next<TResponse> next, CancellationToken ct)
    {
        log.Add($"→ {typeof(TRequest).Name}");
        var response = await next();
        log.Add($"← {typeof(TRequest).Name}: {response}");
        return response;
    }
}

public interface IRule<in TRequest>
{
    IEnumerable<string> Check(TRequest request);
}

/// <summary>Перевірка форми: якщо є зауваження, далі не пускає.</summary>
public sealed class ValidationBehavior<TRequest>(IEnumerable<IRule<TRequest>> rules)
    : IBehavior<TRequest, string>
    where TRequest : IRequest<string>
{
    public Task<string> HandleAsync(TRequest request, Next<string> next, CancellationToken ct)
    {
        var problems = rules.SelectMany(r => r.Check(request)).ToList();
        return problems.Count > 0 ? Task.FromResult("відмова: " + string.Join("; ", problems)) : next();
    }
}
