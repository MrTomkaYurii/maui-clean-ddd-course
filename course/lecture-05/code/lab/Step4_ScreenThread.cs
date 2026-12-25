using System.Collections.Concurrent;

namespace GymBooking.Screens.Lab.Step4;

/// <summary>
/// Навчальна модель потоку інтерфейсу: один потік, одна черга справ, і продовження після await
/// повертаються в ту саму чергу. Так само влаштовано головний потік Android.
/// </summary>
public sealed class ScreenThread : SynchronizationContext, IDisposable
{
    private readonly BlockingCollection<(SendOrPostCallback Work, object? State)> _queue = [];
    private readonly Thread _thread;

    public ScreenThread()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "екран" };
        _thread.Start();
    }

    public int Id => _thread.ManagedThreadId;

    public override void Post(SendOrPostCallback d, object? state) => _queue.Add((d, state));

    /// <summary>Виконати справу на потоці екрана і дочекатися її завершення.</summary>
    public Task RunAsync(Func<Task> work)
    {
        var done = new TaskCompletionSource();
        Post(async _ =>
        {
            try
            {
                await work();
                done.SetResult();
            }
            catch (Exception ex)
            {
                done.SetException(ex);
            }
        }, null);
        return done.Task;
    }

    public void Dispose() => _queue.CompleteAdding();

    private void Run()
    {
        SetSynchronizationContext(this);
        foreach (var (work, state) in _queue.GetConsumingEnumerable())
        {
            work(state);
        }
    }
}
