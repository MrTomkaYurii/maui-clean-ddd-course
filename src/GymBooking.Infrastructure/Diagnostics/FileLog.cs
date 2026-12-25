using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Diagnostics;

/// <summary>Налаштування журналу на пристрої (лекція 7, розділ 7.8).</summary>
public sealed record FileLogOptions(string Directory)
{
    /// <summary>У релізі пишемо попередження і помилки: інформаційні записи заповнили б пам'ять без користі.</summary>
    public LogLevel MinimumLevel { get; init; } = LogLevel.Warning;

    /// <summary>Скільки днів зберігати файли. Старіші видаляються під час першого запису нового дня.</summary>
    public int RetainedDays { get; init; } = 7;

    /// <summary>Найбільший розмір файлу за день. Помилка в циклі не повинна з'їсти пам'ять пристрою.</summary>
    public long MaxFileBytes { get; init; } = 1024 * 1024;

    public TimeProvider Time { get; init; } = TimeProvider.System;
}

/// <summary>
/// Журнал помилок у файлах на пристрої: по файлу на день, сім днів, не більше мегабайта на день.
/// Журнал ніколи не кидає винятків: збій запису в журнал не має зупиняти застосунок,
/// який саме намагається повідомити про інший збій.
/// </summary>
public sealed class FileLog : ILoggerProvider
{
    private const string Prefix = "gymbooking-";
    private const string Extension = ".log";

    private readonly FileLogOptions _options;
    private readonly Lock _gate = new();
    private DateOnly _cleanedOn;
    private DateOnly _overflowNotedOn;

    public FileLog(FileLogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    public string Directory => _options.Directory;

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <summary>Файли журналу від найстарішого до найновішого.</summary>
    public IReadOnlyList<string> Files() =>
        System.IO.Directory.Exists(Directory)
            ? System.IO.Directory.GetFiles(Directory, Prefix + "*" + Extension).Order(StringComparer.Ordinal).ToList()
            : [];

    /// <summary>
    /// Збирає всі файли в один текстовий файл для надсилання розробникові.
    /// Перші рядки — заголовок (версія застосунку, система), щоб звіт можна було прочитати без розпитувань.
    /// </summary>
    /// <returns><c>false</c>, якщо записів немає.</returns>
    public bool ExportTo(string targetPath, IEnumerable<string> header)
    {
        ArgumentNullException.ThrowIfNull(header);
        lock (_gate)
        {
            var files = Files();
            if (files.Count == 0 || files.All(f => new FileInfo(f).Length == 0))
            {
                return false;
            }

            using var target = new StreamWriter(targetPath, append: false, Encoding.UTF8);
            foreach (var line in header)
            {
                target.WriteLine(line);
            }

            foreach (var file in files)
            {
                target.WriteLine();
                target.WriteLine("=== " + Path.GetFileName(file) + " ===");
                target.Write(File.ReadAllText(file, Encoding.UTF8));
            }

            return true;
        }
    }

    public void Dispose()
    {
        // Файл відкривається лише на час одного запису, тож закривати нічого.
    }

    internal bool IsEnabled(LogLevel level) => level != LogLevel.None && level >= _options.MinimumLevel;

    internal void Write(LogLevel level, string category, EventId eventId, string message, Exception? exception)
    {
        var now = _options.Time.GetUtcNow();
        var entry = Format(now, level, category, eventId, message, exception);
        try
        {
            lock (_gate)
            {
                System.IO.Directory.CreateDirectory(Directory);
                var today = DateOnly.FromDateTime(now.UtcDateTime);
                if (_cleanedOn != today)
                {
                    DeleteOldFiles(today);
                    _cleanedOn = today;
                }

                var path = Path.Combine(Directory, Prefix + today.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + Extension);
                var size = File.Exists(path) ? new FileInfo(path).Length : 0;
                if (size + Encoding.UTF8.GetByteCount(entry) > _options.MaxFileBytes)
                {
                    // Один рядок про переповнення замість тисяч однакових записів.
                    if (_overflowNotedOn != today)
                    {
                        File.AppendAllText(path, Format(now, LogLevel.Warning, nameof(FileLog), default,
                            "Журнал за день переповнено, нові записи до кінця дня не зберігаються.", null), Encoding.UTF8);
                        _overflowNotedOn = today;
                    }

                    return;
                }

                File.AppendAllText(path, entry, Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Писати про збій журналу нікуди; застосунок має працювати далі.
        }
    }

    internal static string Format(DateTimeOffset time, LogLevel level, string category, EventId eventId, string message, Exception? exception)
    {
        var text = new StringBuilder()
            .Append(time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture))
            .Append(' ').Append(ShortName(level))
            .Append(' ').Append(category);
        if (eventId.Id != 0)
        {
            text.Append('[').Append(eventId.Id.ToString(CultureInfo.InvariantCulture)).Append(']');
        }

        text.Append(' ').Append(message).AppendLine();
        if (exception is not null)
        {
            // Тип, повідомлення і стек — усе, що потрібно розробникові, щоб знайти місце збою.
            foreach (var line in exception.ToString().Split('\n'))
            {
                text.Append("    ").Append(line.TrimEnd('\r')).AppendLine();
            }
        }

        return text.ToString();
    }

    private static string ShortName(LogLevel level) => level switch
    {
        LogLevel.Trace => "TRC",
        LogLevel.Debug => "DBG",
        LogLevel.Information => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        LogLevel.Critical => "CRT",
        _ => "???",
    };

    private void DeleteOldFiles(DateOnly today)
    {
        var oldest = today.AddDays(-(_options.RetainedDays - 1));
        foreach (var file in Files())
        {
            var stamp = Path.GetFileNameWithoutExtension(file)[Prefix.Length..];
            if (DateOnly.TryParseExact(stamp, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day < oldest)
            {
                File.Delete(file);
            }
        }
    }

    private sealed class FileLogger(FileLog log, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => log.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            if (IsEnabled(logLevel))
            {
                log.Write(logLevel, category, eventId, formatter(state, exception), exception);
            }
        }
    }
}
