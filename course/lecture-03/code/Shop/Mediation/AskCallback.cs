namespace Shop.Mediation;

/// <summary>«Передзвоніть мені»: найменше повідомлення магазину.</summary>
public sealed record AskCallback(string Name, string Phone) : IRequest<string>;

public sealed class AskCallbackRule : IRule<AskCallback>
{
    public IEnumerable<string> Check(AskCallback request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) yield return "не вказано ім'я";
        if (string.IsNullOrWhiteSpace(request.Phone)) yield return "не вказано телефон";
    }
}

public sealed class AskCallbackHandler(ICollection<string> log) : IHandler<AskCallback, string>
{
    public Task<string> HandleAsync(AskCallback request, CancellationToken ct)
    {
        log.Add($"  обробник: дзвонимо {request.Name}");
        return Task.FromResult("прийнято");
    }
}
