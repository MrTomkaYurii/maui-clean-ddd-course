namespace GymBooking.Workshop.Step44_Door;

/// <summary>Диспетчер у найпростішому вигляді: словник «тип повідомлення, обробник».</summary>
public sealed class TinyDispatcher
{
    private readonly Dictionary<Type, Func<object, Task<object?>>> _handlers = [];

    public void Register<TMessage, TResult>(Func<TMessage, Task<TResult>> handler) =>
        _handlers[typeof(TMessage)] = async message => await handler((TMessage)message);

    public async Task<TResult> SendAsync<TResult>(object message) =>
        _handlers.TryGetValue(message.GetType(), out var handler)
            ? (TResult)(await handler(message))!
            : throw new InvalidOperationException($"Немає обробника для {message.GetType().Name}.");
}
