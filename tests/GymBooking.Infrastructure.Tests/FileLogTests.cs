using GymBooking.Infrastructure.Diagnostics;
using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Tests;

/// <summary>Журнал помилок на пристрої (лекція 7, розділ 7.8).</summary>
public sealed class FileLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "gb-log-" + Guid.NewGuid().ToString("N"));
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(2027, 2, 1, 9, 0, 0, TimeSpan.FromHours(2)));

    private FileLog Create(long maxBytes = 1024 * 1024) =>
        new(new FileLogOptions(_directory) { Time = _clock, MaxFileBytes = maxBytes });

    [Fact]
    public void Error_is_written_with_time_level_category_event_and_stack()
    {
        var log = Create();
        var logger = log.CreateLogger("GymBooking.Maui.Services.LoggerErrorReporter");

        logger.LogError(new EventId(1000), new InvalidOperationException("Диск недоступний"), "Неочікувана помилка: {Operation}", "StudioViewModel.Execute");

        var text = File.ReadAllText(log.Files().Single());
        text.ShouldStartWith("2027-02-01T07:00:00.000Z ERR GymBooking.Maui.Services.LoggerErrorReporter[1000] Неочікувана помилка: StudioViewModel.Execute");
        text.ShouldContain("    System.InvalidOperationException: Диск недоступний");
        Path.GetFileName(log.Files().Single()).ShouldBe("gymbooking-20270201.log");
    }

    [Fact]
    public void Information_is_not_written_in_a_release_log()
    {
        var log = Create();

        log.CreateLogger("Test").LogInformation("Застосовую міграції: 1");

        log.Files().ShouldBeEmpty();
    }

    [Fact]
    public void Files_older_than_a_week_are_deleted_on_the_first_write_of_a_day()
    {
        var log = Create();
        var logger = log.CreateLogger("Test");
        logger.LogWarning("день 1");
        _clock.Advance(TimeSpan.FromDays(6));
        logger.LogWarning("день 7");
        log.Files().Count.ShouldBe(2);

        _clock.Advance(TimeSpan.FromDays(1));
        logger.LogWarning("день 8");

        log.Files().Select(Path.GetFileName).ShouldBe(["gymbooking-20270207.log", "gymbooking-20270208.log"]);
    }

    [Fact]
    public void Error_loop_stops_at_the_daily_limit_with_one_note()
    {
        var log = Create(maxBytes: 2000);
        var logger = log.CreateLogger("Test");

        for (var i = 0; i < 200; i++)
        {
            logger.LogError("Повторювана помилка {Number}", i);
        }

        var lines = File.ReadAllLines(log.Files().Single());
        lines.Count(l => l.Contains("переповнено", StringComparison.Ordinal)).ShouldBe(1);
        new FileInfo(log.Files().Single()).Length.ShouldBeLessThan(2200);
    }

    [Fact]
    public void Export_joins_days_under_a_header_and_reports_an_empty_log()
    {
        var log = Create();
        var target = Path.Combine(_directory, "export.txt");
        log.ExportTo(target, ["Запис до спортзалу 1.1 (2)"]).ShouldBeFalse();

        var logger = log.CreateLogger("Test");
        logger.LogWarning("перший день");
        _clock.Advance(TimeSpan.FromDays(1));
        logger.LogWarning("другий день");

        log.ExportTo(target, ["Запис до спортзалу 1.1 (2)"]).ShouldBeTrue();
        var text = File.ReadAllText(target);
        text.ShouldStartWith("Запис до спортзалу 1.1 (2)");
        text.IndexOf("перший день", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("другий день", StringComparison.Ordinal));
    }

    [Fact]
    public void Unwritable_directory_does_not_break_the_app()
    {
        var file = Path.Combine(Path.GetTempPath(), "gb-not-a-dir-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(file, "заважає створити теку");
        var log = new FileLog(new FileLogOptions(file));

        Should.NotThrow(() => log.CreateLogger("Test").LogError("нікуди писати"));
        File.Delete(file);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
