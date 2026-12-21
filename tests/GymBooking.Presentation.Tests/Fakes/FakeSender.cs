using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.Tests.Fakes;

/// <summary>
/// Диспетчер-сценарій: тест заздалегідь каже, що відповісти на кожен тип повідомлення,
/// а після дії перевіряє, які повідомлення ViewModel надіслала.
/// </summary>
public sealed class FakeSender : ISender
{
    private readonly Dictionary<Type, Func<object, Task<object>>> _answers = [];

    public List<object> Sent { get; } = [];

    public FakeSender On<TMessage>(Func<TMessage, Result> answer) => OnAsync<TMessage>(m => Task.FromResult<object>(answer(m)));

    public FakeSender On<TMessage, TResult>(Func<TMessage, Result<TResult>> answer) =>
        OnAsync<TMessage>(m => Task.FromResult<object>(answer(m)));

    public FakeSender OnAsync<TMessage>(Func<TMessage, Task<object>> answer)
    {
        _answers[typeof(TMessage)] = m => answer((TMessage)m);
        return this;
    }

    public FakeSender Throws<TMessage>(Exception exception) =>
        OnAsync<TMessage>(_ => Task.FromException<object>(exception));

    public IEnumerable<T> SentOf<T>() => Sent.OfType<T>();

    public async Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand => (Result)await AnswerAsync(command!);

    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult> => (Result<TResult>)await AnswerAsync(command!);

    public async Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult> => (Result<TResult>)await AnswerAsync(query!);

    private Task<object> AnswerAsync(object message)
    {
        Sent.Add(message);
        return _answers.TryGetValue(message.GetType(), out var answer)
            ? answer(message)
            : throw new InvalidOperationException($"Тест не сказав, що відповісти на {message.GetType().Name}.");
    }
}
