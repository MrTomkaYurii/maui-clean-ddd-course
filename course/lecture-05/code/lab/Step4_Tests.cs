namespace GymBooking.Screens.Lab.Step4;

public class ScreenThreadTests
{
    [Fact]
    public async Task Awaiting_sqlite_still_works_on_the_screen_thread()
    {
        using var screen = new ScreenThread();
        var workedOn = 0;

        await screen.RunAsync(async () => workedOn = (await SlowStudio.CountAsync()).ThreadId);

        workedOn.ShouldBe(screen.Id);
    }

    [Fact]
    public async Task Tap_waits_until_the_query_is_finished()
    {
        using var screen = new ScreenThread();
        var log = new List<string>();

        var load = screen.RunAsync(async () =>
        {
            await SlowStudio.CountAsync();
            log.Add("дані");
        });
        var tap = screen.RunAsync(() => { log.Add("дотик"); return Task.CompletedTask; });
        await Task.WhenAll(load, tap);

        log.ShouldBe(["дані", "дотик"]);          // екран не реагував, доки працювала база
    }

    [Fact]
    public async Task Task_run_frees_the_screen_and_returns_to_it()
    {
        using var screen = new ScreenThread();
        var log = new List<string>();
        int workedOn = 0, continuedOn = 0;

        var load = screen.RunAsync(async () =>
        {
            workedOn = (await Task.Run(SlowStudio.CountAsync)).ThreadId;
            continuedOn = Environment.CurrentManagedThreadId;
            log.Add("дані");
        });
        var tap = screen.RunAsync(() => { log.Add("дотик"); return Task.CompletedTask; });
        await Task.WhenAll(load, tap);

        log.ShouldBe(["дотик", "дані"]);          // дотик оброблено, поки база працює
        workedOn.ShouldNotBe(screen.Id);
        continuedOn.ShouldBe(screen.Id);          // після await ми знову на екрані
    }
}
